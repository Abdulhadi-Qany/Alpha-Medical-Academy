using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using AlphaMedicalAcademy.Server.Services.Community;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/community")]
[Authorize]
public sealed class InstructorCommunityController(
    ApplicationDbContext dbContext,
    InstructorProfileService profiles,
    ForumModerationService moderation) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] Guid? courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected && !courseIds.Contains(selected))
            return Forbid();
        if (courseId is Guid selectedCourse) courseIds = [selectedCourse];

        var discussions = dbContext.ForumDiscussions.AsNoTracking()
            .Where(d => d.CourseId != null && courseIds.Contains(d.CourseId.Value));
        var replies = dbContext.ForumReplies.AsNoTracking()
            .Where(r => r.Status == ContentStatus.Visible && r.Discussion.CourseId != null
                && courseIds.Contains(r.Discussion.CourseId.Value));
        var reports = dbContext.ForumReports.AsNoTracking()
            .Where(r => r.Discussion != null && r.Discussion.CourseId != null
                && courseIds.Contains(r.Discussion.CourseId.Value));
        var now = DateTimeOffset.UtcNow;

        var total = await discussions.CountAsync(cancellationToken);
        var unanswered = await discussions.CountAsync(d => d.Status == ContentStatus.Visible && !d.IsAnswered, cancellationToken);
        var answered = await discussions.CountAsync(d => d.Status == ContentStatus.Visible && d.IsAnswered, cancellationToken);
        var awaitingReview = await reports.CountAsync(r => r.Status == ReportStatus.Open || r.Status == ReportStatus.UnderReview, cancellationToken);
        var reported = awaitingReview;
        var active = await discussions.CountAsync(d => d.Status == ContentStatus.Visible
            && d.LastActivityAtUtc >= now.AddDays(-30), cancellationToken);
        var newContributions = await replies.CountAsync(r => r.CreatedAtUtc >= now.AddDays(-7), cancellationToken);
        var instructorUserIds = await dbContext.InstructorProfiles.AsNoTracking()
            .Select(p => p.UserId)
            .Where(id => id != null)
            .Select(id => id!.Value)
            .ToListAsync(cancellationToken);
        var instructorReplyIds = await replies
            .Where(r => instructorUserIds.Contains(r.AuthorUserId))
            .Select(r => new { r.Id, r.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var responseDurations = new List<double>();
        foreach (var reply in instructorReplyIds)
        {
            var discussionCreated = await dbContext.ForumDiscussions.AsNoTracking()
                .Where(d => d.Replies.Any(r => r.Id == reply.Id))
                .Select(d => d.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
            if (discussionCreated != default)
                responseDurations.Add((reply.CreatedAtUtc - discussionCreated).TotalMinutes);
        }
        var averageResponseMinutes = responseDurations.Count == 0
            ? (double?)null
            : Math.Round(responseDurations.Average(), 1);

        var monthly = await discussions
            .Where(d => d.CreatedAtUtc >= now.AddMonths(-11))
            .GroupBy(d => new { d.CreatedAtUtc.Year, d.CreatedAtUtc.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var activity = Enumerable.Range(0, 12)
            .Select(offset =>
            {
                var month = now.AddMonths(-11 + offset);
                var count = monthly.FirstOrDefault(m => m.Year == month.Year && m.Month == month.Month)?.Count ?? 0;
                return new CommunityMonthCount(new DateTimeOffset(month.Year, month.Month, 1, 0, 0, 0, TimeSpan.Zero), count);
            })
            .ToList();

        return Ok(new InstructorCommunityDashboard(
            total, unanswered, answered, awaitingReview, newContributions, active, reported,
            averageResponseMinutes, activity));
    }

    [HttpGet("discussions")]
    public async Task<IActionResult> Discussions(
        [FromQuery] Guid? courseId,
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] bool? pinned,
        [FromQuery] bool? locked,
        [FromQuery] bool? unanswered,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var query = dbContext.ForumDiscussions.AsNoTracking()
            .Where(d => d.Status == ContentStatus.Visible && d.CourseId != null && courseIds.Contains(d.CourseId.Value));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(d => d.Title.Contains(term) || d.Body.Contains(term) || d.Tags.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(category) && Enum.TryParse<DiscussionCategory>(category, true, out var parsed))
            query = query.Where(d => d.Category == parsed);
        if (pinned.HasValue) query = query.Where(d => d.IsPinned == pinned.Value);
        if (locked.HasValue) query = query.Where(d => d.IsLocked == locked.Value);
        if (unanswered.HasValue) query = query.Where(d => d.IsAnswered != unanswered.Value);

        query = sort switch
        {
            "oldest" => query.OrderBy(d => d.CreatedAtUtc),
            "title" => query.OrderBy(d => d.Title),
            "replies" => query.OrderByDescending(d => d.Replies.Count(r => r.Status == ContentStatus.Visible)),
            _ => query.OrderByDescending(d => d.IsPinned).ThenByDescending(d => d.LastActivityAtUtc)
        };
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new InstructorCommunityDiscussion(
                d.Id, d.Title, d.Category.ToString(), d.CourseId, d.Course != null ? d.Course.Title : null,
                d.LessonId, d.AuthorUserId, d.Author.FirstName + " " + d.Author.LastName,
                d.IsPinned, d.IsLocked, d.IsAnswered, d.Status.ToString(),
                d.Replies.Count(r => r.Status == ContentStatus.Visible),
                d.ViewCount, d.CreatedAtUtc, d.LastActivityAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorCommunityDiscussionPage(items, page, pageSize, total));
    }

    [HttpGet("moderation")]
    public async Task<IActionResult> Moderation([FromQuery] ReportStatus? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        var query = dbContext.ForumReports.AsNoTracking()
            .Where(r => r.Discussion != null && r.Discussion.CourseId != null
                && courseIds.Contains(r.Discussion.CourseId.Value));
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(r => r.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new InstructorCommunityReport(
                r.Id, r.DiscussionId, r.ReplyId, r.ReporterUserId,
                r.Reporter.FirstName + " " + r.Reporter.LastName,
                r.Reason.ToString(), r.Details, r.Status.ToString(),
                r.ReviewedAtUtc, r.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorCommunityReportPage(items, page, pageSize, total));
    }

    [HttpPost("moderation/reports/{reportId:guid}/review")]
    public async Task<IActionResult> ReviewReport(Guid reportId, [FromBody] InstructorReportReviewRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!ForumControllerHelpers.TryGetUserId(User, out var actorId)) return Unauthorized();
        var report = await dbContext.ForumReports.AsNoTracking()
            .Include(r => r.Discussion)
            .SingleOrDefaultAsync(r => r.Id == reportId, cancellationToken);
        if (report?.Discussion?.CourseId is not Guid courseId) return NotFound();
        if (!await EnsureCanManageAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        if (!Enum.TryParse<ReportReviewDecision>(request.Decision, true, out var decision))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown review decision." });
        try
        {
            var result = await moderation.ReviewReportAsync(
                new ForumActor(actorId, false, User.Identity?.Name ?? "Instructor"),
                reportId, decision, request.Notes, cancellationToken);
            return Ok(result);
        }
        catch (ForumException exception)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{discussionId:guid}/status")]
    public async Task<IActionResult> SetDiscussionStatus(Guid discussionId, [FromBody] InstructorContentStatusRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!ForumControllerHelpers.TryGetUserId(User, out var actorId)) return Unauthorized();
        var discussion = await dbContext.ForumDiscussions.AsNoTracking()
            .SingleOrDefaultAsync(d => d.Id == discussionId, cancellationToken);
        if (discussion?.CourseId is not Guid courseId) return NotFound();
        if (!await EnsureCanManageAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        if (!Enum.TryParse<ContentStatus>(request.Status, true, out var status))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown content status." });
        try
        {
            await moderation.SetDiscussionStatusAsync(
                new ForumActor(actorId, false, User.Identity?.Name ?? "Instructor"),
                discussionId, status, request.Reason ?? string.Empty, cancellationToken);
            return NoContent();
        }
        catch (ForumException exception)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpGet("knowledge")]
    public async Task<IActionResult> Knowledge([FromQuery] Guid? courseId, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var query = dbContext.ForumDiscussions.AsNoTracking()
            .Where(d => d.Status == ContentStatus.Visible && d.IsAnswered
                && d.CourseId != null && courseIds.Contains(d.CourseId.Value));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(d => d.Title.Contains(term) || d.Body.Contains(term) || d.Tags.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(d => d.IsPinned).ThenByDescending(d => d.AnsweredAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new InstructorKnowledgeItem(
                d.Id, d.Title, d.Category.ToString(), d.CourseId, d.Course != null ? d.Course.Title : null,
                d.Tags, d.AnsweredReplyId, d.AnsweredByUserId, d.AnsweredAtUtc, d.IsPinned))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorKnowledgePage(items, page, pageSize, total));
    }

    [HttpGet("settings/{courseId:guid}")]
    public async Task<IActionResult> GetSettings(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await EnsureCanManageAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var settings = await dbContext.CourseCommunitySettings.AsNoTracking()
            .SingleOrDefaultAsync(s => s.CourseId == courseId, cancellationToken);
        return Ok(settings ?? new CourseCommunitySettings { Id = Guid.Empty, CourseId = courseId });
    }

    [HttpPut("settings/{courseId:guid}")]
    public async Task<IActionResult> UpdateSettings(Guid courseId, [FromBody] CourseCommunitySettingsUpdate request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await EnsureCanManageAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var settings = await dbContext.CourseCommunitySettings
            .SingleOrDefaultAsync(s => s.CourseId == courseId, cancellationToken);
        if (settings is null)
        {
            settings = new CourseCommunitySettings { Id = Guid.NewGuid(), CourseId = courseId };
            dbContext.CourseCommunitySettings.Add(settings);
        }
        settings.DiscussionsEnabled = request.DiscussionsEnabled;
        settings.QuestionsEnabled = request.QuestionsEnabled;
        settings.StudentTopicsEnabled = request.StudentTopicsEnabled;
        settings.StudentRepliesEnabled = request.StudentRepliesEnabled;
        settings.AttachmentsEnabled = request.AttachmentsEnabled;
        settings.ReactionsEnabled = request.ReactionsEnabled;
        settings.ApprovalRequired = request.ApprovalRequired;
        settings.DiscussionGuidelines = (request.DiscussionGuidelines ?? string.Empty).Trim();
        settings.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories([FromQuery] Guid? courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        var query = dbContext.CommunityCategories.AsNoTracking()
            .Where(c => c.CourseId == null || courseIds.Contains(c.CourseId.Value));
        if (courseId.HasValue) query = query.Where(c => c.CourseId == null || c.CourseId == courseId.Value);
        return Ok(await query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken));
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] CommunityCategoryInput request, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (string.IsNullOrWhiteSpace(request.Name)) return BadBad();
        if (request.CourseId is Guid courseId && !await EnsureCanManageAsync(profile.Id, courseId, cancellationToken))
            return Forbid();
        var existing = await dbContext.CommunityCategories.AsNoTracking()
            .AnyAsync(c => c.CourseId == request.CourseId && c.Name.ToLower() == request.Name.Trim().ToLower(), cancellationToken);
        if (existing) return Conflict(new ProblemDetails { Status = 409, Title = "A category with this name already exists." });
        var category = new CommunityCategory
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            Name = request.Name.Trim(),
            Description = (request.Description ?? string.Empty).Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? "MessagesSquare" : request.Icon.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };
        dbContext.CommunityCategories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(category);
    }

    private async Task<InstructorProfile?> GetProfileAsync(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId)
            ? await profiles.GetByUserIdAsync(userId, cancellationToken)
            : null;
    }

    private async Task<List<Guid>> GetAuthorizedCourseIdsAsync(Guid profileId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profileId)
            .Select(a => a.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private async Task<bool> EnsureCanManageAsync(Guid profileId, Guid courseId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .AnyAsync(a => a.InstructorProfileId == profileId && a.CourseId == courseId && a.CanManageContent, cancellationToken);
    }

    private IActionResult BadBad() => BadRequest(new ProblemDetails { Status = 400, Title = "Category name is required." });

    public sealed record InstructorCommunityDashboard(
        int TotalDiscussions, int UnansweredQuestions, int QuestionsAnswered, int DiscussionsAwaitingReview,
        int NewStudentContributions, int ActiveDiscussions, int ReportedPosts,
        double? AverageResponseTimeMinutes, IReadOnlyList<CommunityMonthCount> Activity);
    public sealed record CommunityMonthCount(DateTimeOffset Month, int DiscussionCount);
    public sealed record InstructorCommunityDiscussion(
        Guid Id, string Title, string Category, Guid? CourseId, string? CourseTitle, Guid? LessonId,
        Guid AuthorUserId, string AuthorName, bool IsPinned, bool IsLocked, bool IsAnswered, string Status,
        int ReplyCount, int ViewCount, DateTimeOffset CreatedAtUtc, DateTimeOffset LastActivityAtUtc);
    public sealed record InstructorCommunityDiscussionPage(IReadOnlyList<InstructorCommunityDiscussion> Items,
        int Page, int PageSize, int TotalCount);
    public sealed record InstructorCommunityReport(
        Guid Id, Guid? DiscussionId, Guid? ReplyId, Guid ReporterUserId, string ReporterName,
        string Reason, string Details, string Status, DateTimeOffset? ReviewedAtUtc, DateTimeOffset CreatedAtUtc);
    public sealed record InstructorCommunityReportPage(IReadOnlyList<InstructorCommunityReport> Items,
        int Page, int PageSize, int TotalCount);
    public sealed record InstructorKnowledgeItem(
        Guid Id, string Title, string Category, Guid? CourseId, string? CourseTitle,
        string Tags, Guid? AnsweredReplyId, Guid? AnsweredByUserId, DateTimeOffset? AnsweredAtUtc, bool IsPinned);
    public sealed record InstructorKnowledgePage(IReadOnlyList<InstructorKnowledgeItem> Items,
        int Page, int PageSize, int TotalCount);
    public sealed record CourseCommunitySettingsUpdate(
        bool DiscussionsEnabled, bool QuestionsEnabled, bool StudentTopicsEnabled, bool StudentRepliesEnabled,
        bool AttachmentsEnabled, bool ReactionsEnabled, bool ApprovalRequired, string? DiscussionGuidelines);
    public sealed record CommunityCategoryInput(
        Guid? CourseId, string Name, string? Description, string? Icon, int DisplayOrder, bool IsActive);
    public sealed record InstructorReportReviewRequest(string Decision, string? Notes);
    public sealed record InstructorContentStatusRequest(string Status, string? Reason);
}
