namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseLesson
{
    public Guid Id { get; set; }

    public Guid SectionId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? Content { get; set; }

    public string? VideoUrl { get; set; }

    public string? ExternalUrl { get; set; }

    public string? ResourceUrl { get; set; }

    public LessonType LessonType { get; set; } = LessonType.TextLesson;

    public bool IsFreePreview { get; set; }

    public bool IsRequired { get; set; } = true;

    public DateTimeOffset? AvailabilityDateUtc { get; set; }

    public Guid? PrerequisiteLessonId { get; set; }

    public int DurationMinutes { get; set; }

    public int Position { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseSection Section { get; set; } = null!;

    public LessonAssessment? Assessment { get; set; }

    public ICollection<LessonResource> Resources { get; set; } = new List<LessonResource>();

    public ICollection<LessonProgress> ProgressRecords { get; set; } = new List<LessonProgress>();

    public ICollection<LessonContentRevision> ContentRevisions { get; set; } = new List<LessonContentRevision>();

    public ICollection<LessonReview> Reviews { get; set; } = new List<LessonReview>();

    public ICollection<EducationalResource> EducationalResources { get; set; } = new List<EducationalResource>();

    public ICollection<ContentAccessRule> AccessRules { get; set; } = new List<ContentAccessRule>();

    public ICollection<MedicalContentSource> MedicalSources { get; set; } = new List<MedicalContentSource>();

    public ICollection<LessonNote> Notes { get; set; } = new List<LessonNote>();

    public ICollection<LessonBookmark> Bookmarks { get; set; } = new List<LessonBookmark>();

    public ICollection<LessonCompletion> Completions { get; set; } = new List<LessonCompletion>();

    public ICollection<LessonReference> LessonReferences { get; set; } = new List<LessonReference>();
}
