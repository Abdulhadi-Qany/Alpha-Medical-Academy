namespace AlphaMedicalAcademy.Server.Data;

public sealed class StudentScheduleItem
{
    public Guid ItemId { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid CourseId { get; set; }
    public string? CourseTitle { get; set; } = string.Empty;
    public string ItemType { get; set; } = string.Empty; // Assignment, Exam, Quiz, LiveClass, StudySession, Lesson
    public string? Title { get; set; } = string.Empty;
    public string? Description { get; set; } = string.Empty;
    public DateTimeOffset StartAtUtc { get; set; }
    public DateTimeOffset? EndAtUtc { get; set; }
    public string? Duration { get; set; }
    public string? ThumbnailUrl { get; set; } = string.Empty;
}