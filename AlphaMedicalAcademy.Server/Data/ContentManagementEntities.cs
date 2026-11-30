namespace AlphaMedicalAcademy.Server.Data;

public enum LessonContentType
{
    Text,
    RichText,
    Video,
    Audio,
    Pdf,
    Presentation,
    ExternalLink,
    Quiz,
    Assignment,
    PracticalActivity,
    Interactive,
    Embedded
}

public enum LessonReviewStatus
{
    Draft,
    PendingReview,
    Approved,
    Rejected,
    Published
}

public enum ResourceAccessLevel
{
    Public,
    EnrolledStudents,
    InstructorsOnly,
    AdministratorsOnly
}

public sealed class LessonContentRevision
{
    public Guid Id { get; set; }

    public Guid LessonId { get; set; }

    public int RevisionNumber { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string ContentHtml { get; set; } = string.Empty;

    public string ContentHtmlSanitized { get; set; } = string.Empty;

    public string? SourceReference { get; set; }

    public string? MedicalDisclaimer { get; set; }

    public bool IsAiGenerated { get; set; }

    public bool RequiresMedicalReview { get; set; }

    public string? ChangeSummary { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseLesson Lesson { get; set; } = null!;

    public ApplicationUser? ChangedBy { get; set; }
}

public sealed class LessonReview
{
    public Guid Id { get; set; }

    public Guid LessonId { get; set; }

    public LessonReviewStatus Status { get; set; } = LessonReviewStatus.Draft;

    public string? ReviewerNotes { get; set; }

    public string? MedicalAccuracyNotes { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseLesson Lesson { get; set; } = null!;

    public ApplicationUser? ReviewedBy { get; set; }
}

public sealed class EducationalResource
{
    public Guid Id { get; set; }

    public Guid LessonId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? FilePath { get; set; }

    public string? OriginalFileName { get; set; }

    public string? ContentType { get; set; }

    public long FileSizeBytes { get; set; }

    public string? ExternalUrl { get; set; }

    public ResourceType ResourceType { get; set; } = ResourceType.Document;

    public ResourceAccessLevel AccessLevel { get; set; } = ResourceAccessLevel.EnrolledStudents;

    public bool IsDownloadable { get; set; } = true;

    public bool IsPreviewable { get; set; } = true;

    public string? SourceReference { get; set; }

    public int DownloadCount { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseLesson Lesson { get; set; } = null!;
}

public enum ResourceType
{
    Document,
    Presentation,
    Image,
    Audio,
    Video,
    Worksheet,
    StudyGuide,
    MedicalDiagram,
    Reference,
    Other
}

public sealed class ContentAccessRule
{
    public Guid Id { get; set; }

    public Guid LessonId { get; set; }

    public string? Role { get; set; }

    public string? DepartmentId { get; set; }

    public bool RequireEnrollment { get; set; } = true;

    public bool RequirePrerequisite { get; set; } = false;

    public DateTimeOffset? AvailableFromUtc { get; set; }

    public DateTimeOffset? AvailableUntilUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseLesson Lesson { get; set; } = null!;
}

public sealed class MedicalContentSource
{
    public Guid Id { get; set; }

    public Guid LessonId { get; set; }

    public string SourceName { get; set; } = string.Empty;

    public string? SourceType { get; set; }

    public string? SourceUrl { get; set; }

    public string? PublicationDate { get; set; }

    public string? Author { get; set; }

    public string? Citation { get; set; }

    public bool IsPrimarySource { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseLesson Lesson { get; set; } = null!;
}

public sealed class LessonNote
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid LessonId { get; set; }

    public string Content { get; set; } = string.Empty;

    public int? PositionSeconds { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public CourseLesson Lesson { get; set; } = null!;
}