namespace AlphaMedicalAcademy.Server.Data;

public enum ReminderSeverity
{
    Overdue,
    DueSoon,
    StartingSoon,
    Stale
}

public sealed class StudentReminder
{
    public Guid ReferenceId { get; set; }
    public Guid StudentUserId { get; set; }
    public string ReminderType { get; set; } = string.Empty; // Assignment, Exam, LiveClass, Lesson
    public ReminderSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTimeOffset DueAtUtc { get; set; }
    public Guid CourseId { get; set; }
    public int SortOrder { get; set; }
}