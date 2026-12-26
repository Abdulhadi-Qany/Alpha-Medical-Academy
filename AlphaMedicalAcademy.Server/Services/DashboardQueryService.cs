using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Data.StudyPlanner;
using AlphaMedicalAcademy.Server.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

public interface IDashboardQueryService
{
    Task<StudentDashboardSummary?> GetDashboardSummaryAsync(Guid studentUserId, CancellationToken ct = default);
    Task<PagedResult<StudentCourseProgress>> GetCourseProgressAsync(Guid studentUserId, PaginationParams pagination, CancellationToken ct = default);
    Task<PagedResult<StudentUpcomingActivity>> GetUpcomingActivityAsync(Guid studentUserId, UpcomingActivityQueryParams query, CancellationToken ct = default);
    Task<PagedResult<StudentScheduleItem>> GetScheduleAsync(Guid studentUserId, ScheduleQueryParams query, CancellationToken ct = default);
    Task<StudentNotificationPreview?> GetNotificationPreviewAsync(Guid studentUserId, CancellationToken ct = default);
    Task<PagedResult<StudentReminder>> GetRemindersAsync(Guid studentUserId, RemindersQueryParams query, CancellationToken ct = default);
    Task<PagedResult<StudentRecentActivity>> GetRecentActivityAsync(Guid studentUserId, RecentActivityQueryParams query, CancellationToken ct = default);
    Task<PagedResult<StudentLearningAnalytics>> GetLearningAnalyticsAsync(Guid studentUserId, LearningAnalyticsQueryParams query, CancellationToken ct = default);
    Task<PagedResult<LessonBookmark>> GetBookmarksAsync(Guid studentUserId, PaginationParams pagination, CancellationToken ct = default);
    Task<LessonBookmark?> GetBookmarkByIdAsync(Guid studentUserId, Guid bookmarkId, CancellationToken ct = default);
    Task<LessonBookmark> CreateBookmarkAsync(Guid studentUserId, CreateBookmarkRequest request, CancellationToken ct = default);
    Task<bool> DeleteBookmarkAsync(Guid studentUserId, Guid bookmarkId, CancellationToken ct = default);
    Task<AcademicCalendarDto> GetAcademicCalendarAsync(Guid studentUserId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct = default);
    Task<CourseProgressDetailDto?> GetCourseProgressDetailAsync(Guid studentUserId, Guid courseId, CancellationToken ct = default);
    Task<ResumeLessonDto?> GetNextLessonToResumeAsync(Guid studentUserId, Guid courseId, CancellationToken ct = default);
    Task<StudyPlannerDashboardSummaryDto> GetStudyPlannerSummaryAsync(Guid studentUserId, CancellationToken ct = default);
    Task<AssessmentExamDashboardSummaryDto> GetAssessmentExamSummaryAsync(Guid studentUserId, CancellationToken ct = default);
    Task<CertificateDashboardSummaryDto> GetCertificateDashboardSummaryAsync(Guid studentUserId, CancellationToken ct = default);
}

public sealed class DashboardQueryService(ApplicationDbContext db) : IDashboardQueryService
{
    public async Task<StudentDashboardSummary?> GetDashboardSummaryAsync(Guid studentUserId, CancellationToken ct = default)
    {
        return await db.StudentDashboardSummaries
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentUserId == studentUserId, ct);
    }

    public async Task<PagedResult<StudentCourseProgress>> GetCourseProgressAsync(Guid studentUserId, PaginationParams pagination, CancellationToken ct = default)
    {
        var p = pagination.Normalize();
        var query = db.StudentCourseProgresses.AsNoTracking().Where(s => s.StudentUserId == studentUserId);

        // Apply sorting
        query = p.SortBy?.ToLowerInvariant() switch
        {
            "enrolledatutc" => p.SortDirection == "desc"
                ? query.OrderByDescending(s => s.EnrolledAtUtc)
                : query.OrderBy(s => s.EnrolledAtUtc),
            "coursetitle" => p.SortDirection == "desc"
                ? query.OrderByDescending(s => s.CourseTitle)
                : query.OrderBy(s => s.CourseTitle),
            "completionpercent" => p.SortDirection == "desc"
                ? query.OrderByDescending(s => s.LessonCompletionPercent)
                : query.OrderBy(s => s.LessonCompletionPercent),
            _ => query.OrderByDescending(s => s.EnrolledAtUtc)
        };

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((p.Page - 1) * p.PageSize)
            .Take(p.PageSize)
            .ToListAsync(ct);

        return PagedResult<StudentCourseProgress>.Create(items, totalCount, p);
    }

    public async Task<PagedResult<StudentUpcomingActivity>> GetUpcomingActivityAsync(Guid studentUserId, UpcomingActivityQueryParams query, CancellationToken ct = default)
    {
        var p = query.ToPaginationParams().Normalize();
        var cutoff = DateTimeOffset.UtcNow.AddDays(query.Days);
        var q = db.StudentUpcomingActivities.AsNoTracking().Where(s => s.StudentUserId == studentUserId && s.ScheduledAtUtc <= cutoff);

        if (query.Urgency.HasValue)
            q = q.Where(s => s.Urgency == query.Urgency.Value);
        if (!string.IsNullOrWhiteSpace(query.ActivityType))
            q = q.Where(s => s.ActivityType == query.ActivityType);
        if (query.CourseId.HasValue)
            q = q.Where(s => s.CourseId == query.CourseId.Value);

        q = p.SortBy?.ToLowerInvariant() switch
        {
            "scheduledatutc" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.ScheduledAtUtc)
                : q.OrderBy(s => s.ScheduledAtUtc),
            "duedatutc" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.DueAtUtc)
                : q.OrderBy(s => s.DueAtUtc),
            "urgency" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.Urgency)
                : q.OrderBy(s => s.Urgency),
            _ => q.OrderBy(s => s.ScheduledAtUtc).ThenBy(s => s.SortOrder)
        };

        var totalCount = await q.CountAsync(ct);
        var items = await q
            .Skip((p.Page - 1) * p.PageSize)
            .Take(p.PageSize)
            .ToListAsync(ct);

        return PagedResult<StudentUpcomingActivity>.Create(items, totalCount, p);
    }

    public async Task<PagedResult<StudentScheduleItem>> GetScheduleAsync(Guid studentUserId, ScheduleQueryParams query, CancellationToken ct = default)
    {
        var p = query.ToPaginationParams().Normalize();
        var q = db.StudentScheduleItems.AsNoTracking().Where(s => s.StudentUserId == studentUserId);

        if (query.From.HasValue)
            q = q.Where(s => s.EndAtUtc >= query.From.Value || s.StartAtUtc >= query.From.Value);
        if (query.To.HasValue)
            q = q.Where(s => s.StartAtUtc <= query.To.Value);
        if (!string.IsNullOrWhiteSpace(query.ItemType))
            q = q.Where(s => s.ItemType == query.ItemType);
        if (query.CourseId.HasValue)
            q = q.Where(s => s.CourseId == query.CourseId.Value);

        q = p.SortBy?.ToLowerInvariant() switch
        {
            "startatutc" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.StartAtUtc)
                : q.OrderBy(s => s.StartAtUtc),
            "endatutc" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.EndAtUtc)
                : q.OrderBy(s => s.EndAtUtc),
            _ => q.OrderBy(s => s.StartAtUtc)
        };

        var totalCount = await q.CountAsync(ct);
        var items = await q
            .Skip((p.Page - 1) * p.PageSize)
            .Take(p.PageSize)
            .ToListAsync(ct);

        return PagedResult<StudentScheduleItem>.Create(items, totalCount, p);
    }

    public async Task<StudentNotificationPreview?> GetNotificationPreviewAsync(Guid studentUserId, CancellationToken ct = default)
    {
        return await db.StudentNotificationPreviews
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentUserId == studentUserId, ct);
    }

    public async Task<PagedResult<StudentReminder>> GetRemindersAsync(Guid studentUserId, RemindersQueryParams query, CancellationToken ct = default)
    {
        var p = query.ToPaginationParams().Normalize();
        var q = db.StudentReminders.AsNoTracking().Where(s => s.StudentUserId == studentUserId);

        if (query.Severity.HasValue)
            q = q.Where(s => s.Severity == query.Severity.Value);
        if (!string.IsNullOrWhiteSpace(query.ReminderType))
            q = q.Where(s => s.ReminderType == query.ReminderType);
        if (query.CourseId.HasValue)
            q = q.Where(s => s.CourseId == query.CourseId.Value);

        q = p.SortBy?.ToLowerInvariant() switch
        {
            "dueatutc" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.DueAtUtc)
                : q.OrderBy(s => s.DueAtUtc),
            "severity" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.Severity)
                : q.OrderBy(s => s.Severity),
            _ => q.OrderByDescending(s => s.Severity).ThenBy(s => s.DueAtUtc).ThenBy(s => s.SortOrder)
        };

        var totalCount = await q.CountAsync(ct);
        var items = await q
            .Skip((p.Page - 1) * p.PageSize)
            .Take(p.PageSize)
            .ToListAsync(ct);

        return PagedResult<StudentReminder>.Create(items, totalCount, p);
    }

    public async Task<PagedResult<StudentRecentActivity>> GetRecentActivityAsync(Guid studentUserId, RecentActivityQueryParams query, CancellationToken ct = default)
    {
        var p = query.ToPaginationParams().Normalize();
        var q = db.StudentRecentActivities.AsNoTracking().Where(s => s.StudentUserId == studentUserId);

        if (!string.IsNullOrWhiteSpace(query.ActivityType))
            q = q.Where(s => s.ActivityType == query.ActivityType);
        if (query.CourseId.HasValue)
            q = q.Where(s => s.CourseId == query.CourseId.Value);
        if (query.From.HasValue)
            q = q.Where(s => s.OccurredAtUtc >= query.From.Value);
        if (query.To.HasValue)
            q = q.Where(s => s.OccurredAtUtc <= query.To.Value);

        q = p.SortBy?.ToLowerInvariant() switch
        {
            "occurredatutc" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.OccurredAtUtc)
                : q.OrderBy(s => s.OccurredAtUtc),
            _ => q.OrderByDescending(s => s.OccurredAtUtc)
        };

        var limit = query.Limit > 0 && query.Limit <= 100 ? query.Limit : 20;
        var totalCount = await q.CountAsync(ct);
        var items = await q
            .Skip((p.Page - 1) * p.PageSize)
            .Take(Math.Min(p.PageSize, limit))
            .ToListAsync(ct);

        return PagedResult<StudentRecentActivity>.Create(items, totalCount, p);
    }

    public async Task<PagedResult<StudentLearningAnalytics>> GetLearningAnalyticsAsync(Guid studentUserId, LearningAnalyticsQueryParams query, CancellationToken ct = default)
    {
        var p = query.ToPaginationParams().Normalize();
        var cutoff = DateTime.UtcNow.AddDays(-query.Weeks * 7);
        var q = db.StudentLearningAnalytics.AsNoTracking().Where(s => s.StudentUserId == studentUserId && s.WeekStart >= cutoff);

        q = p.SortBy?.ToLowerInvariant() switch
        {
            "weekstart" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.WeekStart)
                : q.OrderBy(s => s.WeekStart),
            "studyminutes" => p.SortDirection == "desc"
                ? q.OrderByDescending(s => s.StudyMinutes)
                : q.OrderBy(s => s.StudyMinutes),
            _ => q.OrderBy(s => s.WeekStart)
        };

        var totalCount = await q.CountAsync(ct);
        var items = await q
            .Skip((p.Page - 1) * p.PageSize)
            .Take(p.PageSize)
            .ToListAsync(ct);

        return PagedResult<StudentLearningAnalytics>.Create(items, totalCount, p);
    }

    public async Task<PagedResult<LessonBookmark>> GetBookmarksAsync(Guid studentUserId, PaginationParams pagination, CancellationToken ct = default)
    {
        var p = pagination.Normalize();
        var query = db.LessonBookmarks.AsNoTracking().Where(b => b.StudentUserId == studentUserId);

        query = p.SortBy?.ToLowerInvariant() switch
        {
            "createdatutc" => p.SortDirection == "desc"
                ? query.OrderByDescending(b => b.CreatedAtUtc)
                : query.OrderBy(b => b.CreatedAtUtc),
            "lessontitle" => p.SortDirection == "desc"
                ? query.OrderByDescending(b => b.Lesson.Title)
                : query.OrderBy(b => b.Lesson.Title),
            _ => query.OrderByDescending(b => b.CreatedAtUtc)
        };

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Include(b => b.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course)
            .Skip((p.Page - 1) * p.PageSize)
            .Take(p.PageSize)
            .ToListAsync(ct);

        return PagedResult<LessonBookmark>.Create(items, totalCount, p);
    }

    public async Task<LessonBookmark?> GetBookmarkByIdAsync(Guid studentUserId, Guid bookmarkId, CancellationToken ct = default)
    {
        return await db.LessonBookmarks
            .AsNoTracking()
            .Include(b => b.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(b => b.Id == bookmarkId && b.StudentUserId == studentUserId, ct);
    }

    public async Task<LessonBookmark> CreateBookmarkAsync(Guid studentUserId, CreateBookmarkRequest request, CancellationToken ct = default)
    {
        var bookmark = new LessonBookmark
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentUserId,
            LessonId = request.LessonId,
            Type = request.Type,
            ResourceId = request.ResourceId,
            VideoPositionSeconds = request.VideoPositionSeconds,
            Note = request.Note,
            CreatedAtUtc = DateTimeOffset.UtcNow,
        };
        db.LessonBookmarks.Add(bookmark);
        await db.SaveChangesAsync(ct);
        return bookmark;
    }

    public async Task<bool> DeleteBookmarkAsync(Guid studentUserId, Guid bookmarkId, CancellationToken ct = default)
    {
        var bookmark = await db.LessonBookmarks
            .FirstOrDefaultAsync(b => b.Id == bookmarkId && b.StudentUserId == studentUserId, ct);
        if (bookmark == null) return false;
        db.LessonBookmarks.Remove(bookmark);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<AcademicCalendarDto> GetAcademicCalendarAsync(Guid studentUserId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct = default)
    {
        var scheduleQuery = db.StudentScheduleItems.AsNoTracking().Where(s => s.StudentUserId == studentUserId);
        if (from.HasValue) scheduleQuery = scheduleQuery.Where(s => s.EndAtUtc >= from.Value || s.StartAtUtc >= from.Value);
        if (to.HasValue) scheduleQuery = scheduleQuery.Where(s => s.StartAtUtc <= to.Value);
        var scheduleItems = await scheduleQuery.OrderBy(s => s.StartAtUtc).ToListAsync(ct);

        var activityQuery = db.StudentUpcomingActivities.AsNoTracking().Where(s => s.StudentUserId == studentUserId);
        var cutoff = DateTimeOffset.UtcNow.AddDays(30);
        activityQuery = activityQuery.Where(s => s.ScheduledAtUtc <= cutoff);
        if (from.HasValue) activityQuery = activityQuery.Where(s => s.ScheduledAtUtc >= from.Value);
        if (to.HasValue) activityQuery = activityQuery.Where(s => s.ScheduledAtUtc <= to.Value);
        var upcomingActivities = await activityQuery.OrderBy(s => s.ScheduledAtUtc).ToListAsync(ct);

        var reminderQuery = db.StudentReminders.AsNoTracking().Where(s => s.StudentUserId == studentUserId);
        if (from.HasValue) reminderQuery = reminderQuery.Where(s => s.DueAtUtc >= from.Value);
        if (to.HasValue) reminderQuery = reminderQuery.Where(s => s.DueAtUtc <= to.Value);
        var reminders = await reminderQuery.OrderBy(s => s.DueAtUtc).ToListAsync(ct);

        return new AcademicCalendarDto
        {
            ScheduleItems = scheduleItems.Select(StudentScheduleItemDto.FromEntity).ToList(),
            UpcomingActivities = upcomingActivities.Select(StudentUpcomingActivityDto.FromEntity).ToList(),
            Reminders = reminders.Select(StudentReminderDto.FromEntity).ToList(),
        };
    }

    public async Task<CourseProgressDetailDto?> GetCourseProgressDetailAsync(Guid studentUserId, Guid courseId, CancellationToken ct = default)
    {
        // Verify enrollment
        var enrollment = await db.Enrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.StudentUserId == studentUserId && e.CourseId == courseId, ct);
        if (enrollment == null) return null;

        var course = await db.Courses.AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => new { c.Id, c.Title })
            .FirstOrDefaultAsync(ct);
        if (course == null) return null;

        // Get all lessons with progress
        var lessons = await db.CourseLessons.AsNoTracking()
            .Where(cl => cl.Section.CourseId == courseId)
            .OrderBy(cl => cl.Section.Position)
            .ThenBy(cl => cl.Position)
            .Select(cl => new
            {
                cl.Id,
                cl.Title,
                cl.SectionId,
                SectionTitle = cl.Section.Title,
                SectionPosition = cl.Section.Position,
                cl.Position,
                cl.IsRequired,
                cl.DurationMinutes
            })
            .ToListAsync(ct);

        var lessonIds = lessons.Select(l => l.Id).ToArray();
        var completedLessonIds = await db.LessonCompletions.AsNoTracking()
            .Where(lc => lc.StudentUserId == studentUserId && lessonIds.Contains(lc.LessonId) && lc.Status == CompletionStatus.Completed)
            .Select(lc => lc.LessonId)
            .ToListAsync(ct);
        var completedSet = completedLessonIds.ToHashSet();

        var progressRecords = await db.LessonProgress.AsNoTracking()
            .Where(lp => lp.StudentUserId == studentUserId && lessonIds.Contains(lp.LessonId))
            .ToListAsync(ct);
        var progressMap = progressRecords.ToDictionary(lp => lp.LessonId);

        // Get sections
        var sections = lessons.GroupBy(l => l.SectionId)
            .Select(g => new
            {
                SectionId = g.Key,
                SectionTitle = g.First().SectionTitle,
                Position = g.First().SectionPosition,
                Lessons = g.ToList()
            })
            .OrderBy(s => s.Position)
            .ToList();

        var sectionProgress = sections.Select(s => new SectionProgressDto
        {
            SectionId = s.SectionId,
            SectionTitle = s.SectionTitle,
            Position = s.Position,
            TotalLessons = s.Lessons.Count,
            CompletedLessons = s.Lessons.Count(l => completedSet.Contains(l.Id)),
            Lessons = s.Lessons.Select(l =>
            {
                var isCompleted = completedSet.Contains(l.Id);
                var progress = progressMap.GetValueOrDefault(l.Id);
                var isInProgress = progress != null && !isCompleted;
                return new LessonProgressDto
                {
                    LessonId = l.Id,
                    Title = l.Title,
                    Position = l.Position,
                    IsRequired = l.IsRequired,
                    IsCompleted = isCompleted,
                    IsInProgress = isInProgress,
                    WatchedPercent = progress?.WatchedPercent ?? 0,
                    LastPositionSeconds = progress?.LastPositionSeconds ?? 0,
                    TotalDurationSeconds = progress?.TotalDurationSeconds,
                    LastAccessedAtUtc = progress?.LastAccessedAtUtc
                };
            }).ToList()
        }).ToList();

        var totalLessons = lessons.Count;
        var completedLessons = completedSet.Count;
        var inProgressLessons = progressRecords.Count(lp => !completedSet.Contains(lp.LessonId));
        var completionPercent = totalLessons > 0 ? Math.Round(completedLessons * 100.0 / totalLessons, 1) : 0;

        // Find next lesson to resume
        ResumeLessonDto? nextLesson = null;
        var allLessonsInOrder = lessons.OrderBy(l => l.SectionPosition).ThenBy(l => l.Position).ToList();
        
        // First, find the first incomplete required lesson
        var nextIncompleteRequired = allLessonsInOrder.FirstOrDefault(l => l.IsRequired && !completedSet.Contains(l.Id));
        
        if (nextIncompleteRequired != null)
        {
            var progress = progressMap.GetValueOrDefault(nextIncompleteRequired.Id);
            nextLesson = new ResumeLessonDto
            {
                LessonId = nextIncompleteRequired.Id,
                SectionId = nextIncompleteRequired.SectionId,
                LessonTitle = nextIncompleteRequired.Title,
                SectionTitle = nextIncompleteRequired.SectionTitle,
                Position = nextIncompleteRequired.Position,
                WatchedPercent = progress?.WatchedPercent ?? 0,
                LastPositionSeconds = progress?.LastPositionSeconds ?? 0,
                TotalDurationSeconds = progress?.TotalDurationSeconds,
                HasProgress = progress != null
            };
        }
        else
        {
            // If all required are done, find first incomplete optional lesson
            var nextIncompleteOptional = allLessonsInOrder.FirstOrDefault(l => !completedSet.Contains(l.Id));
            if (nextIncompleteOptional != null)
            {
                var progress = progressMap.GetValueOrDefault(nextIncompleteOptional.Id);
                nextLesson = new ResumeLessonDto
                {
                    LessonId = nextIncompleteOptional.Id,
                    SectionId = nextIncompleteOptional.SectionId,
                    LessonTitle = nextIncompleteOptional.Title,
                    SectionTitle = nextIncompleteOptional.SectionTitle,
                    Position = nextIncompleteOptional.Position,
                    WatchedPercent = progress?.WatchedPercent ?? 0,
                    LastPositionSeconds = progress?.LastPositionSeconds ?? 0,
                    TotalDurationSeconds = progress?.TotalDurationSeconds,
                    HasProgress = progress != null
                };
            }
        }

        return new CourseProgressDetailDto
        {
            CourseId = course.Id,
            CourseTitle = course.Title,
            TotalLessons = totalLessons,
            CompletedLessons = completedLessons,
            InProgressLessons = inProgressLessons,
            CompletionPercent = completionPercent,
            NextLesson = nextLesson,
            Sections = sectionProgress
        };
    }

    public async Task<ResumeLessonDto?> GetNextLessonToResumeAsync(Guid studentUserId, Guid courseId, CancellationToken ct = default)
    {
        var detail = await GetCourseProgressDetailAsync(studentUserId, courseId, ct);
        return detail?.NextLesson;
    }

    public async Task<StudyPlannerDashboardSummaryDto> GetStudyPlannerSummaryAsync(Guid studentUserId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1);

        var sessions = await db.StudySessions.AsNoTracking()
            .Include(s => s.Course)
            .Where(s => s.StudentUserId == studentUserId)
            .OrderBy(s => s.StartAtUtc)
            .ToListAsync(ct);

        var plans = await db.StudyPlans.AsNoTracking()
            .Where(p => p.StudentUserId == studentUserId)
            .ToListAsync(ct);

        var todaySessions = sessions
            .Where(s => s.StartAtUtc >= todayStart && s.StartAtUtc < todayEnd)
            .Select(s => StudentStudySessionDto.FromEntity(s))
            .ToList();

        var upcomingSessions = sessions
            .Where(s => s.StartAtUtc >= todayEnd && s.Status != StudySessionStatus.Completed)
            .OrderBy(s => s.StartAtUtc)
            .Take(5)
            .Select(s => StudentStudySessionDto.FromEntity(s))
            .ToList();

        var activePlanSummaries = plans.Select(p =>
        {
            var planSessions = sessions.Where(s => s.CourseId.HasValue).ToList();
            return StudentStudyPlanSummaryDto.FromEntity(p, planSessions);
        }).ToList();

        var totalSessions = sessions.Count;
        var completedSessions = sessions.Count(s => s.Status == StudySessionStatus.Completed);
        var plannedSessions = sessions.Count(s => s.Status == StudySessionStatus.Planned);
        var inProgressSessions = sessions.Count(s => s.Status == StudySessionStatus.InProgress);
        var totalPlannedMinutes = sessions.Sum(s => s.DurationMinutes);
        var totalCompletedMinutes = sessions.Where(s => s.Status == StudySessionStatus.Completed).Sum(s => s.DurationMinutes);
        var completionRate = totalPlannedMinutes > 0 ? Math.Round((double)totalCompletedMinutes / totalPlannedMinutes * 100, 1) : 0;

        // Calculate streaks
        var completedDates = sessions
            .Where(s => s.Status == StudySessionStatus.Completed && s.CompletedAtUtc.HasValue)
            .Select(s => s.CompletedAtUtc!.Value.Date)
            .Distinct()
            .OrderByDescending(d => d)
            .ToList();

        var currentStreak = 0;
        var longestStreak = 0;
        var cursor = now.Date;

        if (completedDates.Contains(cursor))
        {
            currentStreak = 1;
            cursor = cursor.AddDays(-1);
        }
        else if (completedDates.Contains(cursor.AddDays(-1)))
        {
            currentStreak = 0;
            cursor = cursor.AddDays(-1);
        }
        else
        {
            cursor = cursor.AddDays(-1);
        }

        while (completedDates.Contains(cursor))
        {
            currentStreak++;
            cursor = cursor.AddDays(-1);
        }

        var tempStreak = 0;
        DateTimeOffset? prevDate = null;
        foreach (var date in completedDates.OrderBy(d => d))
        {
            if (prevDate.HasValue && date == prevDate.Value.AddDays(1))
                tempStreak++;
            else
                tempStreak = 1;
            longestStreak = Math.Max(longestStreak, tempStreak);
            prevDate = date;
        }

        return new StudyPlannerDashboardSummaryDto
        {
            TotalSessions = totalSessions,
            CompletedSessions = completedSessions,
            PlannedSessions = plannedSessions,
            InProgressSessions = inProgressSessions,
            TotalPlannedMinutes = totalPlannedMinutes,
            TotalCompletedMinutes = totalCompletedMinutes,
            CompletionRate = completionRate,
            CurrentStreakDays = currentStreak,
            LongestStreakDays = longestStreak,
            UpcomingSessions = upcomingSessions,
            TodaySessions = todaySessions,
            ActivePlans = activePlanSummaries,
        };
    }

    public async Task<AssessmentExamDashboardSummaryDto> GetAssessmentExamSummaryAsync(Guid studentUserId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        var attempts = await db.ExamAttempts.AsNoTracking()
            .Include(a => a.Exam)
            .ThenInclude(e => e.Course)
            .Include(a => a.Exam)
            .ThenInclude(e => e.ExamQuestions)
            .Where(a => a.StudentUserId == studentUserId)
            .OrderByDescending(a => a.StartedAtUtc)
            .ToListAsync(ct);

        var totalExams = attempts.Select(a => a.ExamId).Distinct().Count();
        var examsAttempted = attempts.Count(a => a.Status == Data.ExamAttemptStatus.Submitted
            || a.Status == Data.ExamAttemptStatus.AutoSubmitted
            || a.Status == Data.ExamAttemptStatus.Graded);
        var examsPassed = attempts.Count(a => a.Passed);
        var averageScorePercent = attempts.Count > 0
            ? Math.Round(attempts.Average(a => a.ScorePercent), 1)
            : 0;
        var lastAttemptedAt = attempts.FirstOrDefault()?.StartedAtUtc;

        var upcomingAssessments = attempts
            .Where(a => a.Status == Data.ExamAttemptStatus.NotStarted || a.Status == Data.ExamAttemptStatus.InProgress)
            .OrderBy(a => a.StartedAtUtc)
            .Take(5)
            .Select(a => new StudentExamAttemptDto
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.Exam.Title,
                CourseId = a.Exam.CourseId,
                CourseTitle = a.Exam.Course?.Title ?? string.Empty,
                AttemptNumber = a.AttemptNumber,
                Status = a.Status,
                ScorePercent = a.ScorePercent,
                Passed = a.Passed,
                TimeSpentSeconds = a.TimeSpentSeconds,
                StartedAtUtc = a.StartedAtUtc,
                SubmittedAtUtc = a.SubmittedAtUtc,
                GradedAtUtc = a.GradedAtUtc,
                TotalQuestions = a.Exam.ExamQuestions.Count,
            })
            .ToList();

        var recentResults = attempts
            .Where(a => a.Status == Data.ExamAttemptStatus.Submitted
                || a.Status == Data.ExamAttemptStatus.AutoSubmitted
                || a.Status == Data.ExamAttemptStatus.Graded)
            .Take(5)
            .Select(a => new StudentExamAttemptDto
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.Exam.Title,
                CourseId = a.Exam.CourseId,
                CourseTitle = a.Exam.Course?.Title ?? string.Empty,
                AttemptNumber = a.AttemptNumber,
                Status = a.Status,
                ScorePercent = a.ScorePercent,
                Passed = a.Passed,
                TimeSpentSeconds = a.TimeSpentSeconds,
                StartedAtUtc = a.StartedAtUtc,
                SubmittedAtUtc = a.SubmittedAtUtc,
                GradedAtUtc = a.GradedAtUtc,
                TotalQuestions = a.Exam.ExamQuestions.Count,
            })
            .ToList();

        var byCourse = attempts
            .GroupBy(a => a.Exam.CourseId)
            .Select(g => new StudentAssessmentSummaryDto
            {
                CourseId = g.Key,
                CourseTitle = g.First().Exam.Course?.Title ?? string.Empty,
                TotalExams = g.Select(a => a.ExamId).Distinct().Count(),
                ExamsAttempted = g.Count(a => a.Status == Data.ExamAttemptStatus.Submitted
                    || a.Status == Data.ExamAttemptStatus.AutoSubmitted
                    || a.Status == Data.ExamAttemptStatus.Graded),
                ExamsPassed = g.Count(a => a.Passed),
                TotalQuizzes = 0,
                QuizzesAttempted = 0,
                QuizzesPassed = 0,
                TotalLessonAssessments = 0,
                LessonAssessmentsPassed = 0,
                AverageScorePercent = g.Count() > 0 ? Math.Round(g.Average(a => a.ScorePercent), 1) : 0,
                LastAttemptedAtUtc = g.Max(a => a.StartedAtUtc),
            })
            .ToList();

        return new AssessmentExamDashboardSummaryDto
        {
            TotalExams = totalExams,
            ExamsAttempted = examsAttempted,
            ExamsPassed = examsPassed,
            TotalQuizzes = 0,
            QuizzesAttempted = 0,
            QuizzesPassed = 0,
            TotalLessonAssessments = 0,
            LessonAssessmentsPassed = 0,
            AverageScorePercent = averageScorePercent,
            UpcomingAssessments = upcomingAssessments,
            RecentResults = recentResults,
            ByCourse = byCourse,
        };
    }

    public async Task<CertificateDashboardSummaryDto> GetCertificateDashboardSummaryAsync(Guid studentUserId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        var certificates = await db.CourseCertificates.AsNoTracking()
            .Include(c => c.Enrollment)
            .ThenInclude(e => e.Course)
            .Where(c => c.Enrollment.StudentUserId == studentUserId)
            .OrderByDescending(c => c.IssuedAtUtc)
            .ToListAsync(ct);

        var totalCertificates = certificates.Count;
        var issuedCertificates = certificates.Count(c => c.Status == CertificateStatus.Issued);
        var revokedCertificates = certificates.Count(c => c.Status == CertificateStatus.Revoked);
        var totalLearningHours = certificates.Sum(c => c.LearningHours);

        var recentCertificates = certificates
            .Take(5)
            .Select(c => ToStudentCertificateDto(c))
            .ToList();

        // Eligible pending: enrollments with certificate eligibility but no certificate issued yet
        var certificateIds = certificates.Select(c => c.EnrollmentId).ToHashSet();
        var eligiblePending = await db.Enrollments.AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.StudentUserId == studentUserId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed)
                && e.Course.Status == CourseStatus.Published
                && !certificateIds.Contains(e.Id))
            .Take(5)
            .Select(e => new StudentCertificateDto
            {
                CertificateId = Guid.Empty,
                EnrollmentId = e.Id,
                CourseId = e.CourseId,
                CertificateNumber = string.Empty,
                VerificationCode = null,
                RecipientName = string.Empty,
                CourseTitle = e.Course.Title,
                InstructorName = null,
                CertificateType = string.Empty,
                LearningHours = e.Course.LearningHours,
                Status = CertificateStatus.Issued,
                IssuedAtUtc = default,
                CompletionDateUtc = null,
                RevokedAtUtc = null,
                RevocationReason = null,
                VerificationCount = 0,
                LastVerifiedAtUtc = null,
                IsReissued = false,
                VerificationUrl = string.Empty,
            })
            .ToListAsync(ct);

        return new CertificateDashboardSummaryDto
        {
            TotalCertificates = totalCertificates,
            IssuedCertificates = issuedCertificates,
            RevokedCertificates = revokedCertificates,
            EligiblePendingCount = eligiblePending.Count,
            TotalLearningHours = totalLearningHours,
            RecentCertificates = recentCertificates,
            EligiblePending = eligiblePending,
        };
    }

    private static StudentCertificateDto ToStudentCertificateDto(CourseCertificate c) => new()
    {
        CertificateId = c.Id,
        EnrollmentId = c.EnrollmentId,
        CourseId = c.Enrollment.CourseId,
        CertificateNumber = c.CertificateNumber,
        VerificationCode = c.VerificationCode,
        RecipientName = c.RecipientName,
        CourseTitle = c.CourseTitle,
        InstructorName = c.InstructorName,
        CertificateType = c.CertificateType.ToString(),
        LearningHours = c.LearningHours,
        Status = c.Status,
        IssuedAtUtc = c.IssuedAtUtc,
        CompletionDateUtc = c.CompletionDateUtc,
        RevokedAtUtc = c.RevokedAtUtc,
        RevocationReason = c.RevocationReason,
        VerificationCount = c.VerificationCount,
        LastVerifiedAtUtc = c.LastVerifiedAtUtc,
        IsReissued = c.IsReissued,
        VerificationUrl = $"/certificates/verify/{c.CertificateNumber}",
    };
}