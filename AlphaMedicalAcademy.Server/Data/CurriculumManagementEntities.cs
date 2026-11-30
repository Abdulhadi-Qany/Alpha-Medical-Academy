namespace AlphaMedicalAcademy.Server.Data;

public enum LessonType
{
    VideoLecture,
    TextLesson,
    PdfResource,
    Presentation,
    AudioLesson,
    ExternalLink,
    Quiz,
    Assignment,
    PracticalActivity
}

public sealed class LessonResource
{
    public Guid Id { get; set; }

    public Guid LessonId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Url { get; set; }

    public string? FilePath { get; set; }

    public string? ContentType { get; set; }

    public long FileSizeBytes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseLesson Lesson { get; set; } = null!;
}