using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/progress")]
[Authorize]
public sealed class ProgressAnalyticsController(ApplicationDbContext dbContext, AlphaMedicalAcademy.Server.Auth.ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.StudentUserId == studentId)
            .ToListAsync();

        var courseIds = enrollments.Select(e => e.CourseId).ToHashSet();

        var totalCourses = enrollments.Count;
        var activeCourses = enrollments.Count(e => e.Status == EnrollmentStatus.Active);
        var completedCourses = enrollments.Count(e => e.Status == EnrollmentStatus.Completed);

        var lessonProgress = await dbContext.LessonProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId)
            .ToListAsync();

        var totalLessonsCompleted = lessonProgress.Count;
        var totalWatchTimeMinutes = lessonProgress.Sum(p => p.TotalWatchTimeSeconds) / 60.0;
        var totalAccessCount = lessonProgress.Sum(p => p.AccessCount);
        var lastActivity = lessonProgress.Max(p => p.LastAccessedAtUtc);

        var assessmentAttempts = await dbContext.AssessmentAttempts.AsNoTracking()
            .Where(a => a.StudentUserId == studentId)
            .ToListAsync();

        var assessmentsTaken = assessmentAttempts.Count;
        var assessmentsPassed = assessmentAttempts.Count(a => a.Passed);
        var averageScore = assessmentAttempts.Count > 0 ? assessmentAttempts.Average(a => a.ScorePercent) : 0;

        var notesCount = await dbContext.LessonNotes.CountAsync(n => n.StudentUserId == studentId);
        var bookmarksCount = await dbContext.LessonBookmarks.CountAsync(b => b.StudentUserId == studentId);

        var streak = await CalculateStreakAsync(studentId);

        var courseProgress = await GetCourseProgressDetails(studentId, courseIds);

        return Ok(new ProgressOverviewResponse(
            TotalCourses: totalCourses,
            ActiveCourses: activeCourses,
            CompletedCourses: completedCourses,
            TotalLessonsCompleted: lessonProgress.Count,
            TotalWatchTimeMinutes: Math.Round(totalWatchTimeMinutes, 1),
            TotalAccessCount: totalAccessCount,
            AssessmentsTaken: assessmentsTaken,
            AssessmentsPassed: assessmentsPassed,
            AverageScore: Math.Round(averageScore, 1),
            NotesCount: notesCount,
            BookmarksCount: bookmarksCount,
            CurrentStreakDays: streak,
            LongestStreakDays: await GetLongestStreakAsync(studentId),
            LastActivityAtUtc: lastActivity,
            CourseProgress: courseProgress));
    }

    [HttpGet("study-time")]
    public async Task<IActionResult> GetStudyTime(
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
        var dailyTime = await dbContext.LessonProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId && p.LastPlaybackAtUtc >= cutoff)
            .GroupBy(p => p.LastPlaybackAtUtc!.Value.Date)
            .Select(g => new DailyStudyTimeResponse(g.Key, g.Sum(p => p.TotalWatchTimeSeconds) / 60.0))
            .OrderBy(r => r.Date)
            .ToListAsync();

        return Ok(dailyTime);
    }

    [HttpGet("course/{courseId:guid}")]
    public async Task<IActionResult> GetCourseProgress(Guid courseId, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var enrollment = await dbContext.Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(e => e.StudentUserId == studentId && e.CourseId == courseId);
        if (enrollment is null) return NotFound();

        var course = await dbContext.Courses.AsNoTracking()
            .Include(c => c.Sections)
                .ThenInclude(s => s.Lessons)
            .SingleOrDefaultAsync(c => c.Id == courseId);

        if (course is null) return NotFound();

        var lessonIds = course.Sections.SelectMany(s => s.Lessons).Select(l => l.Id).ToHashSet();
        var lessonProgress = await dbContext.LessonProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId && lessonIds.Contains(p.LessonId))
            .ToListAsync();

        var assessmentIds = course.Sections.SelectMany(s => s.Lessons)
            .SelectMany(l => l.Assessment != null ? new[] { l.Assessment.Id } : Array.Empty<Guid>())
            .ToHashSet();
        var attempts = await dbContext.AssessmentAttempts.AsNoTracking()
            .Where(a => a.StudentUserId == studentId && assessmentIds.Contains(a.AssessmentId))
            .ToListAsync();

        var lessonsCompleted = lessonProgress.Count(p => lessonIds.Contains(p.LessonId));
        var totalLessons = lessonIds.Count;
        var totalWatchTime = lessonProgress.Sum(p => p.TotalWatchTimeSeconds) / 60.0;
        var assessmentsPassed = attempts.Count(a => a.Passed);
        var totalAssessments = assessmentIds.Count;

        var progressPercent = (totalLessons + totalAssessments) == 0 ? 0
            : Math.Round((double)(lessonsCompleted + assessmentsPassed) * 100.0 / (totalLessons + totalAssessments), 1);

        return Ok(new CourseProgressDetailResponse(
            CourseId: courseId,
            CourseTitle: course.Title,
            LessonsCompleted: lessonsCompleted,
            TotalLessons: totalLessons,
            AssessmentsPassed: assessmentsPassed,
            TotalAssessments: totalAssessments,
            ProgressPercent: progressPercent,
            TotalWatchTimeMinutes: Math.Round(lessonProgress.Sum(p => p.TotalWatchTimeSeconds) / 60.0, 1),
            LastAccessedAtUtc: lessonProgress.Max(p => p.LastAccessedAtUtc)));
    }

    [HttpGet("streak")]
    public async Task<IActionResult> GetStreak(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var current = await CalculateStreakAsync(studentId);
        var longest = await GetLongestStreakAsync(studentId);
        return Ok(new { CurrentStreak = current, LongestStreak = longest });
    }

    private async Task<int> CalculateStreakAsync(Guid studentId)
    {
        var dates = await dbContext.LessonProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId && p.LastPlaybackAtUtc != null)
            .Select(p => p.LastPlaybackAtUtc!.Value.Date)
            .Distinct()
            .OrderByDescending(d => d)
            .ToListAsync();

        if (dates.Count == 0) return 0;

        var streak = 1;
        var today = DateTimeOffset.UtcNow.Date;
        var expected = dates.Contains(today) ? today : today.AddDays(-1);

        for (int i = 1; i < dates.Count; i++)
        {
            if (dates[i] == expected.AddDays(-1))
            {
                streak++;
                expected = dates[i];
            }
            else break;
        }

        return streak;
    }

    private async Task<int> GetLongestStreakAsync(Guid studentId)
    {
        var dates = await dbContext.LessonProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId && p.LastPlaybackAtUtc != null)
            .Select(p => p.LastPlaybackAtUtc!.Value.Date)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();

        if (dates.Count == 0) return 0;

        var longest = 1;
        var current = 1;
        for (int i = 1; i < dates.Count; i++)
        {
            if (dates[i] == dates[i - 1].AddDays(1))
            {
                current++;
                longest = Math.Max(longest, current);
            }
            else current = 1;
        }
        return longest;
    }

    private async Task<IReadOnlyCollection<CourseProgressSummaryResponse>> GetCourseProgressDetails(Guid studentId, HashSet<Guid> courseIds)
    {
        if (courseIds.Count == 0) return Array.Empty<CourseProgressSummaryResponse>();

        var totalByCourse = await dbContext.CourseSections.AsNoTracking()
            .Where(s => courseIds.Contains(s.CourseId))
            .SelectMany(s => s.Lessons)
            .GroupBy(l => l.Section.CourseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseId, x => x.Count);

        var completedByCourse = await (from lp in dbContext.LessonProgress.AsNoTracking()
            where lp.StudentUserId == studentId
            join l in dbContext.CourseLessons.AsNoTracking() on lp.LessonId equals l.Id
            join s in dbContext.CourseSections.AsNoTracking() on l.SectionId equals s.Id
            where courseIds.Contains(s.CourseId)
            select s.CourseId)
            .GroupBy(courseId => courseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseId, x => x.Count);

        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.StudentUserId == studentId && courseIds.Contains(e.CourseId))
            .Include(e => e.Course)
            .ToListAsync();

        return enrollments.Select(e =>
        {
            var total = totalByCourse.GetValueOrDefault(e.CourseId, 0);
            var completed = completedByCourse.GetValueOrDefault(e.CourseId, 0);
            var pct = total > 0 ? Math.Round((double)completed / total * 100, 1) : 0.0;
            return new CourseProgressSummaryResponse(e.CourseId, e.Course.Title, e.Course.Status == CourseStatus.Published ? 1 : 0, completed, total, pct);
        }).ToList();
    }

}

public sealed record ProgressOverviewResponse(
    int TotalCourses,
    int ActiveCourses,
    int CompletedCourses,
    int TotalLessonsCompleted,
    double TotalWatchTimeMinutes,
    int TotalAccessCount,
    int AssessmentsTaken,
    int AssessmentsPassed,
    double AverageScore,
    int NotesCount,
    int BookmarksCount,
    int CurrentStreakDays,
    int LongestStreakDays,
    DateTimeOffset? LastActivityAtUtc,
    IReadOnlyCollection<CourseProgressSummaryResponse> CourseProgress);

public sealed record DailyStudyTimeResponse(DateTimeOffset Date, double Minutes);

public sealed record CourseProgressDetailResponse(
    Guid CourseId,
    string CourseTitle,
    int LessonsCompleted,
    int TotalLessons,
    int AssessmentsPassed,
    int TotalAssessments,
    double ProgressPercent,
    double TotalWatchTimeMinutes,
    DateTimeOffset? LastAccessedAtUtc);

public sealed record CourseProgressSummaryResponse(
    Guid CourseId,
    string CourseTitle,
    int Status,
    int LessonsCompleted,
    int TotalLessons,
    double ProgressPercent);