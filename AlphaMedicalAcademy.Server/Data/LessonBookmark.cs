namespace AlphaMedicalAcademy.Server.Data;

public sealed class LessonBookmark
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid LessonId { get; set; }

    public BookmarkType Type { get; set; }

    public string? ResourceId { get; set; }

    public double? VideoPositionSeconds { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public CourseLesson Lesson { get; set; } = null!;
}

public enum BookmarkType
{
    Lesson,
    Resource,
    VideoPosition
}