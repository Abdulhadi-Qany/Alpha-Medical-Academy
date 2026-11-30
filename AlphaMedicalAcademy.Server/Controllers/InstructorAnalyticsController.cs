using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/analytics")]
[Authorize(Policy = PermissionCatalog.CoursesManage)]
public sealed class InstructorAnalyticsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("courses/{courseId:guid}")]
    public async Task<IActionResult> GetCourseAnalytics(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking()
            .Where(item => item.Id == courseId)
            .Select(item => new CourseSummary(item.Id, item.Title, item.Status.ToString(), item.InstructorUserId))
            .SingleOrDefaultAsync(cancellationToken);
        if (course is null) return NotFound();
        if (!CanViewCourse(course.InstructorUserId)) return Forbid();

        var enrollmentCount = await dbContext.Enrollments.AsNoTracking()
            .CountAsync(enrollment => enrollment.CourseId == courseId, cancellationToken);
        var lessonCount = await dbContext.CourseLessons.AsNoTracking()
            .CountAsync(lesson => lesson.Section.CourseId == courseId, cancellationToken);
        var completedLessonCount = await dbContext.LessonProgress.AsNoTracking()
            .CountAsync(progress => progress.Lesson.Section.CourseId == courseId, cancellationToken);
        var engagedLearnerCount = await dbContext.LessonProgress.AsNoTracking()
            .Where(progress => progress.Lesson.Section.CourseId == courseId)
            .Select(progress => progress.StudentUserId)
            .Distinct()
            .CountAsync(cancellationToken);
        var completedCourseCount = await dbContext.CourseCertificates.AsNoTracking()
            .CountAsync(certificate => certificate.Enrollment.CourseId == courseId, cancellationToken);

        var attemptsQuery = dbContext.AssessmentAttempts.AsNoTracking()
            .Where(attempt => attempt.Assessment.Lesson.Section.CourseId == courseId);
        var attemptCount = await attemptsQuery.CountAsync(cancellationToken);
        var averageScore = attemptCount == 0
            ? (double?)null
            : await attemptsQuery.AverageAsync(attempt => (double)attempt.ScorePercent, cancellationToken);
        var passedAttemptCount = await attemptsQuery.CountAsync(attempt => attempt.Passed, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var currentMonth = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var firstMonth = currentMonth.AddMonths(-11);
        var monthlyEnrollmentCounts = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.CourseId == courseId && enrollment.EnrolledAtUtc >= firstMonth)
            .GroupBy(enrollment => new { enrollment.EnrolledAtUtc.Year, enrollment.EnrolledAtUtc.Month })
            .Select(group => new MonthCount(group.Key.Year, group.Key.Month, group.Count()))
            .ToListAsync(cancellationToken);
        var monthlyCountLookup = monthlyEnrollmentCounts.ToDictionary(item => (item.Year, item.Month), item => item.Count);
        var monthlyEnrollments = Enumerable.Range(0, 12)
            .Select(offset => firstMonth.AddMonths(offset))
            .Select(month => new MonthlyEnrollmentResponse(month,
                monthlyCountLookup.GetValueOrDefault((month.Year, month.Month))))
            .ToArray();

        var lessons = await dbContext.CourseLessons.AsNoTracking()
            .Where(lesson => lesson.Section.CourseId == courseId)
            .OrderBy(lesson => lesson.Section.Position)
            .ThenBy(lesson => lesson.Position)
            .Select(lesson => new LessonSummary(lesson.Id, lesson.Title,
                lesson.ProgressRecords.Count(), lesson.Assessment == null ? null : lesson.Assessment.Id))
            .ToListAsync(cancellationToken);
        var assessmentIds = lessons.Where(lesson => lesson.AssessmentId.HasValue)
            .Select(lesson => lesson.AssessmentId!.Value).ToArray();
        var lessonAttempts = assessmentIds.Length == 0
            ? []
            : await dbContext.AssessmentAttempts.AsNoTracking()
                .Where(attempt => assessmentIds.Contains(attempt.AssessmentId))
                .GroupBy(attempt => attempt.AssessmentId)
                .Select(group => new AssessmentSummary(group.Key, group.Count(), group.Count(attempt => attempt.Passed), group.Average(attempt => (double)attempt.ScorePercent)))
                .ToListAsync(cancellationToken);
        var assessmentMetrics = lessonAttempts.ToDictionary(item => item.AssessmentId);
        var lessonMetrics = lessons.Select(lesson =>
        {
            assessmentMetrics.TryGetValue(lesson.AssessmentId ?? Guid.Empty, out var assessment);
            var completionPercent = enrollmentCount == 0 || lessonCount == 0
                ? 0
                : Math.Round(lesson.CompletedCount * 100d / enrollmentCount, 1);
            return new LessonAnalyticsResponse(lesson.Id, lesson.Title, lesson.CompletedCount, completionPercent,
                assessment?.AttemptCount ?? 0, assessment is null ? null : Math.Round(assessment.AverageScore, 1),
                assessment is null || assessment.AttemptCount == 0 ? null : Math.Round(assessment.PassedCount * 100d / assessment.AttemptCount, 1));
        }).ToArray();

        var overallProgressPercent = enrollmentCount == 0 || lessonCount == 0
            ? 0
            : Math.Round(completedLessonCount * 100d / ((double)enrollmentCount * lessonCount), 1);
        var completionRatePercent = enrollmentCount == 0
            ? 0
            : Math.Round(completedCourseCount * 100d / enrollmentCount, 1);
        var assessmentPassRatePercent = attemptCount == 0
            ? (double?)null
            : Math.Round(passedAttemptCount * 100d / attemptCount, 1);

        Response.Headers.CacheControl = "no-store";
        return Ok(new CourseAnalyticsResponse(course.Id, course.Title, course.Status, enrollmentCount,
            engagedLearnerCount, lessonCount, completedLessonCount, overallProgressPercent, completedCourseCount,
            completionRatePercent, attemptCount, averageScore is null ? null : Math.Round(averageScore.Value, 1),
            assessmentPassRatePercent, monthlyEnrollments, lessonMetrics));
    }

    private bool CanViewCourse(Guid? instructorUserId)
    {
        if (User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.ReportsRead)) return true;
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(rawUserId, out var userId) && instructorUserId == userId;
    }

    private sealed record CourseSummary(Guid Id, string Title, string Status, Guid? InstructorUserId);
    private sealed record MonthCount(int Year, int Month, int Count);
    private sealed record LessonSummary(Guid Id, string Title, int CompletedCount, Guid? AssessmentId);
    private sealed record AssessmentSummary(Guid AssessmentId, int AttemptCount, int PassedCount, double AverageScore);

    public sealed record MonthlyEnrollmentResponse(DateTimeOffset Month, int EnrollmentCount);

    public sealed record LessonAnalyticsResponse(Guid LessonId, string Title, int CompletedCount,
        double CompletionPercent, int AssessmentAttemptCount, double? AverageAssessmentScorePercent,
        double? AssessmentPassRatePercent);

    public sealed record CourseAnalyticsResponse(Guid CourseId, string CourseTitle, string CourseStatus,
        int EnrollmentCount, int LearnersStarted, int LessonCount, int CompletedLessonRecords,
        double AverageProgressPercent, int CompletedCourseCount, double CourseCompletionRatePercent,
        int AssessmentAttemptCount, double? AverageAssessmentScorePercent, double? AssessmentPassRatePercent,
        IReadOnlyCollection<MonthlyEnrollmentResponse> MonthlyEnrollments,
        IReadOnlyCollection<LessonAnalyticsResponse> Lessons);
}
