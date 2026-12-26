namespace AlphaMedicalAcademy.Server.Data;

public enum ActivityUrgency
{
    Overdue,
    DueSoon,
    AvailableNow,
    StartingSoon,
    LiveNow,
    InProgress,
    Upcoming
}

public sealed class StudentUpcomingActivity
{
    public Guid ActivityId { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string ActivityType { get; set; } = string.Empty; // Assignment, Exam, Quiz, LiveClass, StudySession
    public string ActivityTitle { get; set; } = string.Empty;
    public string ActivityDescription { get; set; } = string.Empty;
    public DateTimeOffset ScheduledAtUtc { get; set; }
    public DateTimeOffset? DueAtUtc { get; set; }
    public ActivityUrgency Urgency { get; set; }
    public int SortOrder { get; set; }
}