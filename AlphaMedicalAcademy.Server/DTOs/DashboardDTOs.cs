using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.DTOs;

public sealed record StudentDashboardSummaryDto
{
    public Guid StudentUserId { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? TimeZone { get; init; }
    public int ActiveEnrollmentsCount { get; init; }
    public int CompletedCoursesCount { get; init; }
    public int PendingEnrollmentsCount { get; init; }
    public decimal TotalStudyHours { get; init; }
    public int LessonsCompletedCount { get; init; }
    public int CertificatesEarnedCount { get; init; }
    public int UnreadNotificationsCount { get; init; }
    public DateTimeOffset? LastActivityAtUtc { get; init; }
    public DateTimeOffset? LastCompletionAtUtc { get; init; }

    public static StudentDashboardSummaryDto FromEntity(Data.StudentDashboardSummary summary) => new()
    {
        StudentUserId = summary.StudentUserId,
        FirstName = summary.FirstName,
        LastName = summary.LastName,
        Email = summary.Email,
        TimeZone = summary.TimeZone ?? "UTC",
        ActiveEnrollmentsCount = summary.ActiveEnrollmentsCount,
        CompletedCoursesCount = summary.CompletedCoursesCount,
        PendingEnrollmentsCount = summary.PendingEnrollmentsCount,
        TotalStudyHours = summary.TotalStudyHours,
        LessonsCompletedCount = summary.LessonsCompletedCount,
        CertificatesEarnedCount = summary.CertificatesEarnedCount,
        UnreadNotificationsCount = summary.UnreadNotificationsCount,
        LastActivityAtUtc = summary.LastActivityAtUtc,
        LastCompletionAtUtc = summary.LastCompletionAtUtc,
    };
}

public sealed record StudentCourseProgressDto
{
    public Guid StudentUserId { get; init; }
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public string CourseSlug { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public Data.EnrollmentStatus EnrollmentStatus { get; init; }
    public DateTimeOffset EnrolledAtUtc { get; init; }
    public DateTimeOffset? CompletedAtUtc { get; init; }
    public DateTimeOffset? ExpiresAtUtc { get; init; }
    public int TotalSections { get; init; }
    public int TotalLessons { get; init; }
    public int RequiredLessons { get; init; }
    public int CompletedLessons { get; init; }
    public int InProgressLessons { get; init; }
    public int TotalLessonAssessments { get; init; }
    public int PassedLessonAssessments { get; init; }
    public int TotalExams { get; init; }
    public int PassedExams { get; init; }
    public int TotalQuizzes { get; init; }
    public int PassedQuizzes { get; init; }
    public int TotalAssignments { get; init; }
    public int SubmittedAssignments { get; init; }
    public int GradedAssignments { get; init; }
    public decimal LessonCompletionPercent { get; init; }
    public decimal? CurrentGradePercent { get; init; }
    public string? LetterGrade { get; init; }
    public bool? CoursePassed { get; init; }
    public Data.GradeReleaseStatus? GradeReleaseStatus { get; init; }

    public static StudentCourseProgressDto FromEntity(Data.StudentCourseProgress progress) => new()
    {
        StudentUserId = progress.StudentUserId,
        CourseId = progress.CourseId,
        CourseTitle = progress.CourseTitle,
        CourseSlug = progress.CourseSlug,
        ThumbnailUrl = progress.ThumbnailUrl,
        EnrollmentStatus = progress.EnrollmentStatus,
        EnrolledAtUtc = progress.EnrolledAtUtc,
        CompletedAtUtc = progress.CompletedAtUtc,
        ExpiresAtUtc = progress.ExpiresAtUtc,
        TotalSections = progress.TotalSections,
        TotalLessons = progress.TotalLessons,
        RequiredLessons = progress.RequiredLessons,
        CompletedLessons = progress.CompletedLessons,
        InProgressLessons = progress.InProgressLessons,
        TotalLessonAssessments = progress.TotalLessonAssessments,
        PassedLessonAssessments = progress.PassedLessonAssessments,
        TotalExams = progress.TotalExams,
        PassedExams = progress.PassedExams,
        TotalQuizzes = progress.TotalQuizzes,
        PassedQuizzes = progress.PassedQuizzes,
        TotalAssignments = progress.TotalAssignments,
        SubmittedAssignments = progress.SubmittedAssignments,
        GradedAssignments = progress.GradedAssignments,
        LessonCompletionPercent = progress.LessonCompletionPercent,
        CurrentGradePercent = progress.CurrentGradePercent,
        LetterGrade = progress.LetterGrade,
        CoursePassed = progress.CoursePassed,
        GradeReleaseStatus = progress.GradeReleaseStatus,
    };
}

public sealed record StudentUpcomingActivityDto
{
    public Guid ActivityId { get; init; }
    public Guid StudentUserId { get; init; }
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public string ActivityType { get; init; } = string.Empty;
    public string ActivityTitle { get; init; } = string.Empty;
    public string ActivityDescription { get; init; } = string.Empty;
    public DateTimeOffset ScheduledAtUtc { get; init; }
    public DateTimeOffset? DueAtUtc { get; init; }
    public Data.ActivityUrgency Urgency { get; init; }
    public int SortOrder { get; init; }

    public static StudentUpcomingActivityDto FromEntity(Data.StudentUpcomingActivity activity) => new()
    {
        ActivityId = activity.ActivityId,
        StudentUserId = activity.StudentUserId,
        CourseId = activity.CourseId,
        CourseTitle = activity.CourseTitle,
        ActivityType = activity.ActivityType,
        ActivityTitle = activity.ActivityTitle,
        ActivityDescription = activity.ActivityDescription,
        ScheduledAtUtc = activity.ScheduledAtUtc,
        DueAtUtc = activity.DueAtUtc,
        Urgency = activity.Urgency,
        SortOrder = activity.SortOrder,
    };
}

public sealed record StudentScheduleItemDto
{
    public Guid ItemId { get; init; }
    public Guid StudentUserId { get; init; }
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public string ItemType { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTimeOffset StartAtUtc { get; init; }
    public DateTimeOffset? EndAtUtc { get; init; }
    public string? Duration { get; init; }
    public string ThumbnailUrl { get; init; } = string.Empty;

    public static StudentScheduleItemDto FromEntity(Data.StudentScheduleItem item) => new()
    {
        ItemId = item.ItemId,
        StudentUserId = item.StudentUserId,
        CourseId = item.CourseId,
        CourseTitle = item.CourseTitle ?? string.Empty,
        ItemType = item.ItemType ?? string.Empty,
        Title = item.Title ?? string.Empty,
        Description = item.Description ?? string.Empty,
        StartAtUtc = item.StartAtUtc,
        EndAtUtc = item.EndAtUtc,
        Duration = item.Duration,
        ThumbnailUrl = item.ThumbnailUrl ?? string.Empty,
    };
}

public sealed record StudentNotificationPreviewDto
{
    public Guid StudentUserId { get; init; }
    public int UnreadCount { get; init; }
    public int TotalCount { get; init; }
    public DateTimeOffset? LatestUnreadAtUtc { get; init; }
    public DateTimeOffset LatestAtUtc { get; init; }

    public static StudentNotificationPreviewDto FromEntity(Data.StudentNotificationPreview preview) => new()
    {
        StudentUserId = preview.StudentUserId,
        UnreadCount = preview.UnreadCount,
        TotalCount = preview.TotalCount,
        LatestUnreadAtUtc = preview.LatestUnreadAtUtc,
        LatestAtUtc = preview.LatestAtUtc,
    };
}

public sealed record StudentReminderDto
{
    public Guid ReferenceId { get; init; }
    public Guid StudentUserId { get; init; }
    public string ReminderType { get; init; } = string.Empty;
    public Data.ReminderSeverity Severity { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public DateTimeOffset DueAtUtc { get; init; }
    public Guid CourseId { get; init; }
    public int SortOrder { get; init; }

    public static StudentReminderDto FromEntity(Data.StudentReminder reminder) => new()
    {
        ReferenceId = reminder.ReferenceId,
        StudentUserId = reminder.StudentUserId,
        ReminderType = reminder.ReminderType,
        Severity = reminder.Severity,
        Title = reminder.Title,
        Message = reminder.Message,
        DueAtUtc = reminder.DueAtUtc,
        CourseId = reminder.CourseId,
        SortOrder = reminder.SortOrder,
    };
}

public sealed record StudentRecentActivityDto
{
    public Guid ActivityId { get; init; }
    public Guid StudentUserId { get; init; }
    public string ActivityType { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string SectionTitle { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public Guid CourseId { get; init; }
    public DateTimeOffset OccurredAtUtc { get; init; }
    public string Metadata { get; init; } = string.Empty;

    public static StudentRecentActivityDto FromEntity(Data.StudentRecentActivity activity) => new()
    {
        ActivityId = activity.ActivityId,
        StudentUserId = activity.StudentUserId,
        ActivityType = activity.ActivityType,
        Title = activity.Title,
        SectionTitle = activity.SectionTitle,
        CourseTitle = activity.CourseTitle,
        CourseId = activity.CourseId,
        OccurredAtUtc = activity.OccurredAtUtc,
        Metadata = activity.Metadata,
    };
}

public sealed record StudentLearningAnalyticsDto
{
    public Guid StudentUserId { get; init; }
    public DateTime WeekStart { get; init; }
    public double StudyMinutes { get; init; }
    public int LessonsCompleted { get; init; }
    public int AssessmentsAttempted { get; init; }
    public int AssessmentsPassed { get; init; }
    public int ExamsAttempted { get; init; }
    public int ExamsPassed { get; init; }
    public int QuizzesAttempted { get; init; }
    public int QuizzesPassed { get; init; }
    public int AssignmentsSubmitted { get; init; }
    public int AssignmentsGraded { get; init; }
    public int LiveClassesAttended { get; init; }
    public int StudySessionsCompleted { get; init; }
    public int ActiveDaysCount { get; init; }

    public static StudentLearningAnalyticsDto FromEntity(Data.StudentLearningAnalytics analytics) => new()
    {
        StudentUserId = analytics.StudentUserId,
        WeekStart = analytics.WeekStart,
        StudyMinutes = analytics.StudyMinutes,
        LessonsCompleted = analytics.LessonsCompleted,
        AssessmentsAttempted = analytics.AssessmentsAttempted,
        AssessmentsPassed = analytics.AssessmentsPassed,
        ExamsAttempted = analytics.ExamsAttempted,
        ExamsPassed = analytics.ExamsPassed,
        QuizzesAttempted = analytics.QuizzesAttempted,
        QuizzesPassed = analytics.QuizzesPassed,
        AssignmentsSubmitted = analytics.AssignmentsSubmitted,
        AssignmentsGraded = analytics.AssignmentsGraded,
        LiveClassesAttended = analytics.LiveClassesAttended,
        StudySessionsCompleted = analytics.StudySessionsCompleted,
        ActiveDaysCount = analytics.ActiveDaysCount,
    };
}

public sealed record PaginationParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; } = "asc";

    public PaginationParams Normalize()
    {
        return this with
        {
            Page = Page < 1 ? 1 : Page,
            PageSize = PageSize < 1 ? 20 : PageSize > 100 ? 100 : PageSize,
            SortDirection = string.Equals(SortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc"
        };
    }
}

public sealed record PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;

    public static PagedResult<T> Create(IReadOnlyList<T> items, int totalCount, PaginationParams pagination)
    {
        var page = pagination.Page;
        var pageSize = pagination.PageSize;
        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        return new PagedResult<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        };
    }

}

public sealed record StudentLibraryResourceDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? OriginalFileName { get; init; }
    public string? ContentType { get; init; }
    public long FileSizeBytes { get; init; }
    public string? ExternalUrl { get; init; }
    public string ResourceType { get; init; } = string.Empty;
    public bool IsDownloadable { get; init; }
    public bool IsPreviewable { get; init; }
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public Guid LessonId { get; init; }
    public string LessonTitle { get; init; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; }
}

public sealed record UpcomingActivityQueryParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; } = "asc";
    public int Days { get; init; } = 30;
    public Data.ActivityUrgency? Urgency { get; init; }
    public string? ActivityType { get; init; }
    public Guid? CourseId { get; init; }

    public PaginationParams ToPaginationParams() => new()
    {
        Page = Page,
        PageSize = PageSize,
        SortBy = SortBy,
        SortDirection = SortDirection,
    };
}

public sealed record ScheduleQueryParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; } = "asc";
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public string? ItemType { get; init; }
    public Guid? CourseId { get; init; }

    public PaginationParams ToPaginationParams() => new()
    {
        Page = Page,
        PageSize = PageSize,
        SortBy = SortBy,
        SortDirection = SortDirection,
    };
}

public sealed record RecentActivityQueryParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; } = "asc";
    public int Limit { get; init; } = 20;
    public string? ActivityType { get; init; }
    public Guid? CourseId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }

    public PaginationParams ToPaginationParams() => new()
    {
        Page = Page,
        PageSize = PageSize,
        SortBy = SortBy,
        SortDirection = SortDirection,
    };
}

public sealed record LearningAnalyticsQueryParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; } = "asc";
    public int Weeks { get; init; } = 12;

    public PaginationParams ToPaginationParams() => new()
    {
        Page = Page,
        PageSize = PageSize,
        SortBy = SortBy,
        SortDirection = SortDirection,
    };
}

public sealed record RemindersQueryParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; } = "asc";
    public Data.ReminderSeverity? Severity { get; init; }
    public string? ReminderType { get; init; }
    public Guid? CourseId { get; init; }

    public PaginationParams ToPaginationParams() => new()
    {
        Page = Page,
        PageSize = PageSize,
        SortBy = SortBy,
        SortDirection = SortDirection,
    };
}

public sealed record StudentBookmarkDto
{
    public Guid Id { get; init; }
    public Guid StudentUserId { get; init; }
    public Guid LessonId { get; init; }
    public string LessonTitle { get; init; } = string.Empty;
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public Data.BookmarkType Type { get; init; }
    public string? ResourceId { get; init; }
    public double? VideoPositionSeconds { get; init; }
    public string? Note { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }

    public static StudentBookmarkDto FromEntity(Data.LessonBookmark bookmark) => new()
    {
        Id = bookmark.Id,
        StudentUserId = bookmark.StudentUserId,
        LessonId = bookmark.LessonId,
        LessonTitle = bookmark.Lesson?.Title ?? string.Empty,
        CourseId = bookmark.Lesson?.Section?.CourseId ?? Guid.Empty,
        CourseTitle = bookmark.Lesson?.Section?.Course?.Title ?? string.Empty,
        Type = bookmark.Type,
        ResourceId = bookmark.ResourceId,
        VideoPositionSeconds = bookmark.VideoPositionSeconds,
        Note = bookmark.Note,
        CreatedAtUtc = bookmark.CreatedAtUtc,
    };
}

public sealed record CreateBookmarkRequest
{
    public Guid LessonId { get; init; }
    public Data.BookmarkType Type { get; init; } = Data.BookmarkType.Lesson;
    public string? ResourceId { get; init; }
    public double? VideoPositionSeconds { get; init; }
    public string? Note { get; init; }
}

public sealed record SnoozeReminderRequest
{
    public int SnoozeMinutes { get; init; } = 15;
}

public sealed record AcademicCalendarDto
{
    public IReadOnlyList<StudentScheduleItemDto> ScheduleItems { get; init; } = Array.Empty<StudentScheduleItemDto>();
    public IReadOnlyList<StudentUpcomingActivityDto> UpcomingActivities { get; init; } = Array.Empty<StudentUpcomingActivityDto>();
    public IReadOnlyList<StudentReminderDto> Reminders { get; init; } = Array.Empty<StudentReminderDto>();
}

public sealed record ResumeLessonDto
{
    public Guid LessonId { get; init; }
    public Guid SectionId { get; init; }
    public string LessonTitle { get; init; } = string.Empty;
    public string SectionTitle { get; init; } = string.Empty;
    public int Position { get; init; }
    public double WatchedPercent { get; init; }
    public double LastPositionSeconds { get; init; }
    public int? TotalDurationSeconds { get; init; }
    public bool HasProgress { get; init; }
}

public sealed record CourseProgressDetailDto
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public int TotalLessons { get; init; }
    public int CompletedLessons { get; init; }
    public int InProgressLessons { get; init; }
    public double CompletionPercent { get; init; }
    public ResumeLessonDto? NextLesson { get; init; }
    public IReadOnlyList<SectionProgressDto> Sections { get; init; } = Array.Empty<SectionProgressDto>();
}

public sealed record SectionProgressDto
{
    public Guid SectionId { get; init; }
    public string SectionTitle { get; init; } = string.Empty;
    public int Position { get; init; }
    public int TotalLessons { get; init; }
    public int CompletedLessons { get; init; }
    public IReadOnlyList<LessonProgressDto> Lessons { get; init; } = Array.Empty<LessonProgressDto>();
}

public sealed record LessonProgressDto
{
    public Guid LessonId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int Position { get; init; }
    public bool IsRequired { get; init; }
    public bool IsCompleted { get; init; }
    public bool IsInProgress { get; init; }
    public double WatchedPercent { get; init; }
    public double LastPositionSeconds { get; init; }
    public int? TotalDurationSeconds { get; init; }
    public DateTimeOffset? LastAccessedAtUtc { get; init; }
}

public sealed record StudentStudySessionDto
{
    public Guid SessionId { get; init; }
    public string Title { get; init; } = string.Empty;
    public Guid? CourseId { get; init; }
    public string? CourseTitle { get; init; }
    public DateTimeOffset StartAtUtc { get; init; }
    public DateTimeOffset EndAtUtc { get; init; }
    public int DurationMinutes { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public DateTimeOffset? CompletedAtUtc { get; init; }

    public static StudentStudySessionDto FromEntity(Data.StudyPlanner.StudySession session) => new()
    {
        SessionId = session.Id,
        Title = session.Title,
        CourseId = session.CourseId,
        CourseTitle = session.Course?.Title,
        StartAtUtc = session.StartAtUtc,
        EndAtUtc = session.EndAtUtc,
        DurationMinutes = session.DurationMinutes,
        Type = session.Type.ToString(),
        Status = session.Status.ToString(),
        Notes = session.Notes,
        CompletedAtUtc = session.CompletedAtUtc,
    };
}

public sealed record StudentStudyPlanSummaryDto
{
    public Guid PlanId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTimeOffset StartDate { get; init; }
    public DateTimeOffset EndDate { get; init; }
    public int TargetMinutesPerWeek { get; init; }
    public int SessionCount { get; init; }
    public int CompletedSessionCount { get; init; }
    public int TotalPlannedMinutes { get; init; }
    public int TotalCompletedMinutes { get; init; }
    public double CompletionPercent { get; init; }

    public static StudentStudyPlanSummaryDto FromEntity(Data.StudyPlanner.StudyPlan plan, IReadOnlyList<Data.StudyPlanner.StudySession> sessions) => new()
    {
        PlanId = plan.Id,
        Name = plan.Name,
        Description = plan.Description,
        StartDate = plan.StartDate,
        EndDate = plan.EndDate,
        TargetMinutesPerWeek = plan.TargetMinutesPerWeek,
        SessionCount = sessions.Count,
        CompletedSessionCount = sessions.Count(s => s.Status == Data.StudyPlanner.StudySessionStatus.Completed),
        TotalPlannedMinutes = sessions.Sum(s => s.DurationMinutes),
        TotalCompletedMinutes = sessions.Where(s => s.Status == Data.StudyPlanner.StudySessionStatus.Completed).Sum(s => s.DurationMinutes),
        CompletionPercent = sessions.Count > 0 ? Math.Round(sessions.Count(s => s.Status == Data.StudyPlanner.StudySessionStatus.Completed) * 100.0 / sessions.Count, 1) : 0,
    };
}

public sealed record StudyPlannerDashboardSummaryDto
{
    public int TotalSessions { get; init; }
    public int CompletedSessions { get; init; }
    public int PlannedSessions { get; init; }
    public int InProgressSessions { get; init; }
    public int TotalPlannedMinutes { get; init; }
    public int TotalCompletedMinutes { get; init; }
    public double CompletionRate { get; init; }
    public int CurrentStreakDays { get; init; }
    public int LongestStreakDays { get; init; }
    public IReadOnlyList<StudentStudySessionDto> UpcomingSessions { get; init; } = Array.Empty<StudentStudySessionDto>();
    public IReadOnlyList<StudentStudySessionDto> TodaySessions { get; init; } = Array.Empty<StudentStudySessionDto>();
    public IReadOnlyList<StudentStudyPlanSummaryDto> ActivePlans { get; init; } = Array.Empty<StudentStudyPlanSummaryDto>();
}

public sealed record StudentExamAttemptDto
{
    public Guid AttemptId { get; init; }
    public Guid ExamId { get; init; }
    public string ExamTitle { get; init; } = string.Empty;
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public int AttemptNumber { get; init; }
    public Data.ExamAttemptStatus Status { get; init; }
    public int ScorePercent { get; init; }
    public bool Passed { get; init; }
    public int TimeSpentSeconds { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public DateTimeOffset? SubmittedAtUtc { get; init; }
    public DateTimeOffset? GradedAtUtc { get; init; }
    public int TotalQuestions { get; init; }
}

public sealed record StudentAssessmentSummaryDto
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public int TotalExams { get; init; }
    public int ExamsAttempted { get; init; }
    public int ExamsPassed { get; init; }
    public int TotalQuizzes { get; init; }
    public int QuizzesAttempted { get; init; }
    public int QuizzesPassed { get; init; }
    public int TotalLessonAssessments { get; init; }
    public int LessonAssessmentsPassed { get; init; }
    public double AverageScorePercent { get; init; }
    public DateTimeOffset? LastAttemptedAtUtc { get; init; }
}

public sealed record AssessmentExamDashboardSummaryDto
{
    public int TotalExams { get; init; }
    public int ExamsAttempted { get; init; }
    public int ExamsPassed { get; init; }
    public int TotalQuizzes { get; init; }
    public int QuizzesAttempted { get; init; }
    public int QuizzesPassed { get; init; }
    public int TotalLessonAssessments { get; init; }
    public int LessonAssessmentsPassed { get; init; }
    public double AverageScorePercent { get; init; }
    public IReadOnlyList<StudentExamAttemptDto> UpcomingAssessments { get; init; } = Array.Empty<StudentExamAttemptDto>();
    public IReadOnlyList<StudentExamAttemptDto> RecentResults { get; init; } = Array.Empty<StudentExamAttemptDto>();
    public IReadOnlyList<StudentAssessmentSummaryDto> ByCourse { get; init; } = Array.Empty<StudentAssessmentSummaryDto>();
}

public sealed record StudentCertificateDto
{
    public Guid CertificateId { get; init; }
    public Guid EnrollmentId { get; init; }
    public Guid CourseId { get; init; }
    public string CertificateNumber { get; init; } = string.Empty;
    public string? VerificationCode { get; init; }
    public string RecipientName { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string? InstructorName { get; init; }
    public string CertificateType { get; init; } = string.Empty;
    public decimal LearningHours { get; init; }
    public CertificateStatus Status { get; init; }
    public DateTimeOffset IssuedAtUtc { get; init; }
    public DateTimeOffset? CompletionDateUtc { get; init; }
    public DateTimeOffset? RevokedAtUtc { get; init; }
    public string? RevocationReason { get; init; }
    public int VerificationCount { get; init; }
    public DateTimeOffset? LastVerifiedAtUtc { get; init; }
    public bool IsReissued { get; init; }
    public string VerificationUrl { get; init; } = string.Empty;
}

public sealed record CertificateDashboardSummaryDto
{
    public int TotalCertificates { get; init; }
    public int IssuedCertificates { get; init; }
    public int RevokedCertificates { get; init; }
    public int EligiblePendingCount { get; init; }
    public decimal TotalLearningHours { get; init; }
    public IReadOnlyList<StudentCertificateDto> RecentCertificates { get; init; } = Array.Empty<StudentCertificateDto>();
    public IReadOnlyList<StudentCertificateDto> EligiblePending { get; init; } = Array.Empty<StudentCertificateDto>();
}

public sealed record StudentAnnouncementDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public AnnouncementType Type { get; init; }
    public Guid? CourseId { get; init; }
    public string? CourseTitle { get; init; }
    public bool IsPinned { get; init; }
    public bool IsRead { get; init; }
    public DateTimeOffset PublishedAtUtc { get; init; }
    public DateTimeOffset? ExpiresAtUtc { get; init; }
    public string AuthorName { get; init; } = string.Empty;
    public string AuthorRole { get; init; } = string.Empty;
}