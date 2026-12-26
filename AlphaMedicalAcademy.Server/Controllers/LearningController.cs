using System.Data;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Learning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/learning")]
[Authorize]
public sealed class LearningController(
    ApplicationDbContext dbContext,
    ILearningEligibilityService eligibility,
    AutomaticCertificateIssuanceService autoIssuance,
    IHubContext<DashboardHub> dashboardHub) : ControllerBase
{
    [HttpGet("courses/{courseId:guid}")]
    public async Task<IActionResult> GetCourseContent(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var result = await eligibility.CheckContentAccessAsync(studentId, courseId, cancellationToken);
        if (!result.CanAccessContent) return NotFound();

        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Id == courseId && item.Status == CourseStatus.Published)
            .Select(item => new
            {
                item.Id,
                item.Title,
                item.Slug,
                Sections = item.Sections.OrderBy(section => section.Position)
                    .Select(section => new
                    {
                        section.Id,
                        section.Title,
                        section.Description,
                        section.Position,
                        Lessons = section.Lessons.OrderBy(lesson => lesson.Position)
                            .Select(lesson => new
                            {
                                lesson.Id,
                                lesson.Title,
                                lesson.Description,
                                lesson.Content,
                                lesson.VideoUrl,
                                lesson.DurationMinutes,
                                lesson.Position
                            }).ToArray()
                    }).ToArray()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (course is null) return NotFound();

        var lessonIds = course.Sections.SelectMany(section => section.Lessons).Select(lesson => lesson.Id).ToArray();
        var completed = await dbContext.LessonProgress.AsNoTracking()
            .Where(progress => progress.StudentUserId == studentId && lessonIds.Contains(progress.LessonId))
            .Select(progress => progress.LessonId)
            .ToListAsync(cancellationToken);
        var completedIds = completed.ToHashSet();

        return Ok(new CourseContentResponse(
            course.Id,
            course.Title,
            course.Slug,
            course.Sections.Select(section => new SectionResponse(
                section.Id,
                section.Title,
                section.Description,
                section.Position,
                section.Lessons.Select(lesson => new LessonResponse(
                    lesson.Id,
                    lesson.Title,
                    lesson.Description,
                    lesson.Content,
                    lesson.VideoUrl,
                    lesson.DurationMinutes,
                    lesson.Position,
                    completedIds.Contains(lesson.Id))).ToArray())).ToArray(),
            completedIds.Count,
            lessonIds.Length));
    }

    [HttpGet("progress/mine")]
    public async Task<IActionResult> GetMyProgress(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var courseIds = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId && enrollment.Course.Status == CourseStatus.Published)
            .Select(enrollment => enrollment.CourseId)
            .ToArrayAsync(cancellationToken);
        if (courseIds.Length == 0) return Ok(Array.Empty<CourseProgressResponse>());

        var lessonStats = await dbContext.CourseLessons.AsNoTracking()
            .Where(lesson => courseIds.Contains(lesson.Section.CourseId))
            .GroupBy(lesson => lesson.Section.CourseId)
            .Select(group => new LessonProgressSummary(group.Key, group.Count(),
                group.Sum(lesson => lesson.ProgressRecords.Count(progress => progress.StudentUserId == studentId))))
            .ToListAsync(cancellationToken);

        var assessmentStats = await dbContext.LessonAssessments.AsNoTracking()
            .Where(assessment => courseIds.Contains(assessment.Lesson.Section.CourseId))
            .GroupBy(assessment => assessment.Lesson.Section.CourseId)
            .Select(group => new AssessmentProgressSummary(group.Key, group.Count(),
                group.Count(assessment => assessment.Attempts.Any(attempt => attempt.StudentUserId == studentId && attempt.Passed)),
                group.Sum(assessment => assessment.Attempts.Count(attempt => attempt.StudentUserId == studentId))))
            .ToListAsync(cancellationToken);

        var activityByCourse = await dbContext.LessonProgress.AsNoTracking()
            .Where(progress => progress.StudentUserId == studentId && courseIds.Contains(progress.Lesson.Section.CourseId))
            .GroupBy(progress => progress.Lesson.Section.CourseId)
            .Select(group => new CourseActivitySummary(group.Key, group.Max(progress => (DateTimeOffset?)progress.CompletedAtUtc)))
            .ToListAsync(cancellationToken);
        var assessmentActivity = await dbContext.AssessmentAttempts.AsNoTracking()
            .Where(attempt => attempt.StudentUserId == studentId && courseIds.Contains(attempt.Assessment.Lesson.Section.CourseId))
            .GroupBy(attempt => attempt.Assessment.Lesson.Section.CourseId)
            .Select(group => new CourseActivitySummary(group.Key, group.Max(attempt => (DateTimeOffset?)attempt.SubmittedAtUtc)))
            .ToListAsync(cancellationToken);
        var certificates = await dbContext.CourseCertificates.AsNoTracking()
            .Where(certificate => certificate.Enrollment.StudentUserId == studentId && courseIds.Contains(certificate.Enrollment.CourseId))
            .Select(certificate => certificate.Enrollment.CourseId)
            .ToArrayAsync(cancellationToken);

        var lessonsByCourse = lessonStats.ToDictionary(item => item.CourseId);
        var assessmentsByCourse = assessmentStats.ToDictionary(item => item.CourseId);
        var lastActivityByCourse = activityByCourse.Concat(assessmentActivity)
            .GroupBy(item => item.CourseId)
            .ToDictionary(group => group.Key, group => group.Max(item => item.LastActivityAtUtc));
        var certifiedCourseIds = certificates.ToHashSet();
        var progress = courseIds.Select(courseId =>
        {
            lessonsByCourse.TryGetValue(courseId, out var lessons);
            assessmentsByCourse.TryGetValue(courseId, out var assessments);
            var totalLessons = lessons?.TotalLessons ?? 0;
            var completedLessons = lessons?.CompletedLessons ?? 0;
            var totalAssessments = assessments?.TotalAssessments ?? 0;
            var passedAssessments = assessments?.PassedAssessments ?? 0;
            var totalItems = totalLessons + totalAssessments;
            var completedItems = completedLessons + passedAssessments;
            return new CourseProgressResponse(courseId, totalLessons, completedLessons, totalAssessments,
                passedAssessments, assessments?.AttemptCount ?? 0, totalItems == 0 ? 0 : Math.Round(completedItems * 100d / totalItems, 1),
                certifiedCourseIds.Contains(courseId), lastActivityByCourse.GetValueOrDefault(courseId));
        }).ToArray();

        Response.Headers.CacheControl = "no-store";
        return Ok(progress);
    }

    [HttpPost("lessons/{lessonId:guid}/complete")]
    public async Task<IActionResult> CompleteLesson(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var lessonCourseId = await dbContext.CourseLessons.AsNoTracking()
            .Where(lesson => lesson.Id == lessonId && lesson.Section.Course.Status == CourseStatus.Published)
            .Select(lesson => (Guid?)lesson.Section.CourseId)
            .SingleOrDefaultAsync(cancellationToken);
        if (!lessonCourseId.HasValue)
            return NotFound();

        var result = await eligibility.CheckContentAccessAsync(studentId, lessonCourseId.Value, cancellationToken);
        if (!result.CanAccessContent)
            return NotFound();

        if (await dbContext.LessonProgress.AnyAsync(progress => progress.StudentUserId == studentId && progress.LessonId == lessonId, cancellationToken))
            return NoContent();

        dbContext.LessonProgress.Add(new LessonProgress
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            LessonId = lessonId,
            CompletedAtUtc = DateTimeOffset.UtcNow
        });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await dbContext.LessonProgress.AsNoTracking().AnyAsync(
                progress => progress.StudentUserId == studentId && progress.LessonId == lessonId, cancellationToken))
                return NoContent();
            throw;
        }

        try { await autoIssuance.EvaluateAndIssueAsync(studentId, lessonCourseId.Value, cancellationToken); }
        catch { /* automatic issuance is best-effort and must never fail the request */ }

        // Trigger real-time dashboard update
        await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
            "dashboardUpdated",
            new { type = "lessonCompleted", lessonId, courseId = lessonCourseId.Value, completedAtUtc = DateTimeOffset.UtcNow },
            cancellationToken);

        return NoContent();
    }

    [HttpGet("certificates/mine")]
    public async Task<IActionResult> GetMyCertificates(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var certificates = await dbContext.CourseCertificates.AsNoTracking()
            .Where(certificate => certificate.Enrollment.StudentUserId == studentId)
            .Include(certificate => certificate.Enrollment).ThenInclude(enrollment => enrollment.Course)
            .OrderByDescending(certificate => certificate.IssuedAtUtc)
            .Select(certificate => new StudentCertificateResponse(
                certificate.Id,
                certificate.EnrollmentId,
                certificate.Enrollment.CourseId,
                certificate.CertificateNumber,
                certificate.VerificationCode,
                certificate.RecipientName,
                certificate.CourseTitle,
                certificate.InstructorName,
                certificate.CertificateType.ToString(),
                certificate.LearningHours,
                certificate.Status.ToString(),
                certificate.IssuedAtUtc,
                certificate.CompletionDateUtc,
                certificate.RevokedAtUtc,
                certificate.RevocationReason,
                certificate.VerificationCount,
                certificate.LastVerifiedAtUtc,
                certificate.IsReissued,
                $"/certificates/verify/{certificate.CertificateNumber}"))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(certificates);
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    private sealed record LessonProgressSummary(Guid CourseId, int TotalLessons, int CompletedLessons);

    private sealed record AssessmentProgressSummary(Guid CourseId, int TotalAssessments, int PassedAssessments,
        int AttemptCount);

    private sealed record CourseActivitySummary(Guid CourseId, DateTimeOffset? LastActivityAtUtc);

    public sealed record CourseContentResponse(Guid Id, string Title, string Slug,
        IReadOnlyCollection<SectionResponse> Sections, int CompletedLessonCount, int TotalLessonCount);

    public sealed record CourseProgressResponse(Guid CourseId, int TotalLessons, int CompletedLessons,
        int TotalAssessments, int PassedAssessments, int AssessmentAttemptCount, double ProgressPercent,
        bool CertificateIssued, DateTimeOffset? LastActivityAtUtc);

    public sealed record SectionResponse(Guid Id, string Title, string Description, int Position,
        IReadOnlyCollection<LessonResponse> Lessons);

    public sealed record LessonResponse(Guid Id, string Title, string Description, string? Content,
        string? VideoUrl, int DurationMinutes, int Position, bool IsCompleted);

    public sealed record StudentCertificateResponse(
        Guid CertificateId,
        Guid EnrollmentId,
        Guid CourseId,
        string CertificateNumber,
        string VerificationCode,
        string RecipientName,
        string CourseTitle,
        string InstructorName,
        string CertificateType,
        decimal LearningHours,
        string Status,
        DateTimeOffset IssuedAtUtc,
        DateTimeOffset? CompletionDateUtc,
        DateTimeOffset? RevokedAtUtc,
        string RevocationReason,
        int VerificationCount,
        DateTimeOffset? LastVerifiedAtUtc,
        bool IsReissued,
        string VerificationUrl);
}
