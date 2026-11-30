using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/lessons")]
[Authorize(Roles = "SuperAdministrator,Administrator,Instructor")]
public sealed class LessonContentController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet("{lessonId:guid}/content")]
    public async Task<IActionResult> GetLessonContent(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .Include(l => l.ContentRevisions)
            .Include(l => l.Reviews)
            .Include(l => l.MedicalSources)
            .Include(l => l.AccessRules)
            .Include(l => l.EducationalResources)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        lesson.ContentRevisions = lesson.ContentRevisions.OrderByDescending(r => r.RevisionNumber).ToList();
        lesson.Reviews = lesson.Reviews.OrderByDescending(r => r.CreatedAtUtc).ToList();

        var latestRevision = lesson.ContentRevisions.FirstOrDefault();
        var latestReview = lesson.Reviews.FirstOrDefault();

        return Ok(new LessonContentDto(
            lesson.Id, lesson.Title, lesson.Description, lesson.Content,
            latestRevision?.ContentHtmlSanitized ?? lesson.Content,
            lesson.LessonType.ToString(), lesson.IsFreePreview, lesson.IsRequired,
            lesson.AvailabilityDateUtc, lesson.PrerequisiteLessonId,
            lesson.DurationMinutes, lesson.Position,
            latestRevision?.SourceReference, latestRevision?.MedicalDisclaimer,
            latestRevision?.IsAiGenerated, latestRevision?.RequiresMedicalReview,
            latestReview?.Status.ToString() ?? "Draft", latestReview?.ReviewerNotes,
            latestReview?.MedicalAccuracyNotes,
            lesson.MedicalSources.Select(s => new MedicalContentSourceDto(s.Id, s.SourceName, s.SourceType,
                s.SourceUrl, s.PublicationDate, s.Author, s.Citation, s.IsPrimarySource)).ToList(),
            lesson.AccessRules.Select(r => new ContentAccessRuleDto(r.Id, r.Role, r.DepartmentId,
                r.RequireEnrollment, r.RequirePrerequisite, r.AvailableFromUtc, r.AvailableUntilUtc)).ToList(),
            latestRevision?.CreatedAtUtc ?? lesson.UpdatedAtUtc
        ));
    }

    [HttpGet("{lessonId:guid}/content/history")]
    public async Task<IActionResult> GetContentHistory(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .Include(l => l.ContentRevisions)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var history = lesson.ContentRevisions
            .OrderByDescending(r => r.RevisionNumber)
            .Select(r => new ContentRevisionDto(r.Id, r.RevisionNumber, r.Title, r.Description,
                r.ChangeSummary, r.IsAiGenerated, r.RequiresMedicalReview,
                r.ChangedByUserId, r.ChangedBy != null ? $"{r.ChangedBy.FirstName} {r.ChangedBy.LastName}" : null,
                r.CreatedAtUtc)).ToList();

        return Ok(history);
    }

    [HttpPost("{lessonId:guid}/content")]
    public async Task<IActionResult> SaveLessonContent(Guid lessonId, SaveLessonContentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .Include(l => l.ContentRevisions)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var sanitizedHtml = SanitizeHtml(request.ContentHtml);

        var nextRevision = lesson.ContentRevisions.Any()
            ? lesson.ContentRevisions.Max(r => r.RevisionNumber) + 1
            : 1;

        var revision = new LessonContentRevision
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            RevisionNumber = nextRevision,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            ContentHtml = request.ContentHtml,
            ContentHtmlSanitized = sanitizedHtml,
            SourceReference = request.SourceReference,
            MedicalDisclaimer = request.MedicalDisclaimer,
            IsAiGenerated = request.IsAiGenerated,
            RequiresMedicalReview = request.RequiresMedicalReview,
            ChangeSummary = request.ChangeSummary,
            ChangedByUserId = userId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        lesson.Content = sanitizedHtml;
        lesson.Title = request.Title.Trim();
        lesson.Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim();
        lesson.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.LessonContentRevisions.Add(revision);

        // Update or create review status
        var existingReview = lesson.Reviews.FirstOrDefault();
        if (existingReview is not null)
        {
            existingReview.Status = request.RequiresMedicalReview ? LessonReviewStatus.PendingReview : LessonReviewStatus.Draft;
            existingReview.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }
        else
        {
            dbContext.LessonReviews.Add(new LessonReview
            {
                Id = Guid.NewGuid(),
                LessonId = lessonId,
                Status = request.RequiresMedicalReview ? LessonReviewStatus.PendingReview : LessonReviewStatus.Draft,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { revisionId = revision.Id, revisionNumber = nextRevision, sanitizedContent = sanitizedHtml });
    }

    [HttpGet("{lessonId:guid}/content/{revisionId:guid}")]
    public async Task<IActionResult> GetContentRevision(Guid lessonId, Guid revisionId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var revision = await dbContext.LessonContentRevisions
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == revisionId && r.LessonId == lessonId, cancellationToken);
        if (revision is null) return NotFound(new ProblemDetails { Status = 404, Title = "Revision not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && revision.Lesson.Section.Course.InstructorUserId != userId && !revision.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        return Ok(new ContentRevisionDto(revision.Id, revision.RevisionNumber, revision.Title, revision.Description,
            revision.ChangeSummary, revision.IsAiGenerated, revision.RequiresMedicalReview,
            revision.ChangedByUserId, revision.ChangedBy != null ? $"{revision.ChangedBy.FirstName} {revision.ChangedBy.LastName}" : null,
            revision.CreatedAtUtc, revision.ContentHtml, revision.ContentHtmlSanitized));
    }

    [HttpPost("{lessonId:guid}/review")]
    public async Task<IActionResult> SubmitForReview(Guid lessonId, SubmitReviewRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .Include(l => l.Reviews)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var existingReview = lesson.Reviews.FirstOrDefault();
        if (existingReview is not null)
        {
            existingReview.Status = LessonReviewStatus.PendingReview;
            existingReview.ReviewerNotes = request.Notes;
            existingReview.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }
        else
        {
            dbContext.LessonReviews.Add(new LessonReview
            {
                Id = Guid.NewGuid(),
                LessonId = lessonId,
                Status = LessonReviewStatus.PendingReview,
                ReviewerNotes = request.Notes,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Lesson submitted for review" });
    }

    [HttpPost("{lessonId:guid}/review/{reviewId:guid}/decision")]
    [Authorize(Roles = "SuperAdministrator,Administrator")]
    public async Task<IActionResult> ReviewDecision(Guid lessonId, Guid reviewId,
        ReviewDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var review = await dbContext.LessonReviews
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(r => r.Id == reviewId && r.LessonId == lessonId, cancellationToken);
        if (review is null) return NotFound(new ProblemDetails { Status = 404, Title = "Review not found" });

        review.Status = request.Approved ? LessonReviewStatus.Approved : LessonReviewStatus.Rejected;
        review.MedicalAccuracyNotes = request.Notes;
        review.ReviewedByUserId = userId;
        review.ReviewedAtUtc = DateTimeOffset.UtcNow;
        review.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = $"Lesson review {(request.Approved ? "approved" : "rejected")}" });
    }

    [HttpPost("{lessonId:guid}/sources")]
    public async Task<IActionResult> AddMedicalSource(Guid lessonId,
        AddMedicalSourceRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var source = new MedicalContentSource
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            SourceName = request.SourceName.Trim(),
            SourceType = request.SourceType,
            SourceUrl = request.SourceUrl,
            PublicationDate = request.PublicationDate,
            Author = request.Author,
            Citation = request.Citation,
            IsPrimarySource = request.IsPrimarySource,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.MedicalContentSources.Add(source);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetLessonContent), new { lessonId },
            new MedicalContentSourceDto(source.Id, source.SourceName, source.SourceType,
                source.SourceUrl, source.PublicationDate, source.Author, source.Citation, source.IsPrimarySource));
    }

    [HttpPost("{lessonId:guid}/access-rules")]
    public async Task<IActionResult> AddAccessRule(Guid lessonId,
        AddAccessRuleRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var rule = new ContentAccessRule
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            Role = request.Role,
            DepartmentId = request.DepartmentId,
            RequireEnrollment = request.RequireEnrollment,
            RequirePrerequisite = request.RequirePrerequisite,
            AvailableFromUtc = request.AvailableFromUtc,
            AvailableUntilUtc = request.AvailableUntilUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.ContentAccessRules.Add(rule);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { ruleId = rule.Id });
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string SanitizeHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        // Remove script tags and their contents
        html = Regex.Replace(html, @"<script\b[^<]*(?:(?!<\/script>)<[^<]*)*<\/script>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        // Remove style tags and their contents
        html = Regex.Replace(html, @"<style\b[^<]*(?:(?!<\/style>)<[^<]*)*<\/style>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        // Remove on* event handlers
        html = Regex.Replace(html, @"\bon\w+\s*=\s*[""'][^""']*[""']", "", RegexOptions.IgnoreCase);

        // Remove javascript: URLs
        html = Regex.Replace(html, @"javascript\s*:", "", RegexOptions.IgnoreCase);

        // Remove iframe, object, embed tags
        html = Regex.Replace(html, @"<\s*/?(iframe|object|embed|applet|form|input|button|select|textarea|meta|link|base)[^>]*>", "", RegexOptions.IgnoreCase);

        return html;
    }

    public sealed record LessonContentDto(Guid Id, string Title, string Description, string? Content,
        string? SanitizedContent, string LessonType, bool IsFreePreview, bool IsRequired,
        DateTimeOffset? AvailabilityDateUtc, Guid? PrerequisiteLessonId,
        int DurationMinutes, int Position, string? SourceReference, string? MedicalDisclaimer,
        bool? IsAiGenerated, bool? RequiresMedicalReview, string ReviewStatus, string? ReviewerNotes,
        string? MedicalAccuracyNotes,
        IReadOnlyCollection<MedicalContentSourceDto> MedicalSources,
        IReadOnlyCollection<ContentAccessRuleDto> AccessRules,
        DateTimeOffset LastUpdated);

    public sealed record ContentRevisionDto(Guid Id, int RevisionNumber, string Title, string Description,
        string? ChangeSummary, bool? IsAiGenerated, bool? RequiresMedicalReview,
        Guid? ChangedByUserId, string? ChangedByName, DateTimeOffset CreatedAtUtc,
        string? ContentHtml = null, string? ContentHtmlSanitized = null);

    public sealed record MedicalContentSourceDto(Guid Id, string SourceName, string? SourceType,
        string? SourceUrl, string? PublicationDate, string? Author, string? Citation, bool IsPrimarySource);

    public sealed record ContentAccessRuleDto(Guid Id, string? Role, string? DepartmentId,
        bool RequireEnrollment, bool RequirePrerequisite,
        DateTimeOffset? AvailableFromUtc, DateTimeOffset? AvailableUntilUtc);

    public sealed record SaveLessonContentRequest(
        [Required, StringLength(180)] string Title,
        [StringLength(2000)] string? Description,
        [Required] string ContentHtml,
        string? SourceReference,
        string? MedicalDisclaimer,
        bool IsAiGenerated,
        bool RequiresMedicalReview,
        string? ChangeSummary);

    public sealed record SubmitReviewRequest(string? Notes);

    public sealed record ReviewDecisionRequest(bool Approved, string? Notes);

    public sealed record AddMedicalSourceRequest(
        [Required, StringLength(200)] string SourceName,
        [StringLength(100)] string? SourceType,
        [StringLength(2048)] string? SourceUrl,
        [StringLength(50)] string? PublicationDate,
        [StringLength(200)] string? Author,
        [StringLength(1000)] string? Citation,
        bool IsPrimarySource);

    public sealed record AddAccessRuleRequest(
        [StringLength(100)] string? Role,
        [StringLength(100)] string? DepartmentId,
        bool RequireEnrollment = true,
        bool RequirePrerequisite = false,
        DateTimeOffset? AvailableFromUtc = null,
        DateTimeOffset? AvailableUntilUtc = null);
}