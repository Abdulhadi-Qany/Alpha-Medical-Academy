namespace AlphaMedicalAcademy.Server.Data;

public enum AssignmentPublicationStatus
{
    Draft,
    Published,
    Unpublished,
    Archived,
    Rejected
}

public sealed class CourseAssignment
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid? SectionId { get; set; }

    public Guid? LessonId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Instructions { get; set; } = string.Empty;

    public int MaxScore { get; set; }

    public int PassingMarks { get; set; }

    public DateTimeOffset? StartsAtUtc { get; set; }

    public DateTimeOffset? DueAtUtc { get; set; }

    public string? LateSubmissionPolicy { get; set; }

    public string? ResubmissionPolicy { get; set; }

    public bool AllowLateSubmissions { get; set; }

    public bool AllowResubmissions { get; set; }

    // Comma-separated list of permitted file extensions (e.g. "pdf,docx,png").
    public string AllowedFileTypes { get; set; } = "pdf,docx,doc,png,jpg,jpeg";

    public int MaxUploadSizeMb { get; set; } = 20;

    // JSON array of reference attachment descriptors: [{ "name": "...", "url": "..." }].
    public string? ReferenceAttachments { get; set; }

    // JSON array of rubric criteria: [{ "id": "...", "title": "...", "description": "...", "maxPoints": 1 }].
    public string? RubricJson { get; set; }

    public bool AllowExternalLink { get; set; }

    public AssignmentGroupMode GroupMode { get; set; } = AssignmentGroupMode.Individual;

    public int GroupMaxSize { get; set; } = 4;

    public bool AllowStudentGroupFormation { get; set; } = true;

    public DateTimeOffset? GroupFormationDeadlineUtc { get; set; }

    public AssignmentPublicationStatus Status { get; set; } = AssignmentPublicationStatus.Draft;

    public DateTimeOffset? PublishedAtUtc { get; set; }

    public DateTimeOffset? ArchivedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public CourseSection? Section { get; set; }

    public CourseLesson? Lesson { get; set; }

    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();

    public ICollection<AssignmentGroup> Groups { get; set; } = new List<AssignmentGroup>();
}

public sealed class AssignmentTemplate
{
    public Guid Id { get; set; }
    public Guid? InstructorUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public string AssignmentType { get; set; } = "Custom";
    public int MaxScore { get; set; } = 100;
    public int PassingMarks { get; set; } = 50;
    public bool AllowLateSubmissions { get; set; }
    public bool AllowResubmissions { get; set; }
    public string AllowedFileTypes { get; set; } = "pdf,docx,doc,png,jpg,jpeg";
    public int MaxUploadSizeMb { get; set; } = 20;
    public string? ReferenceAttachmentsJson { get; set; }
    public string? RubricJson { get; set; }
    public bool AllowExternalLink { get; set; }
    public AssignmentGroupMode GroupMode { get; set; } = AssignmentGroupMode.Individual;
    public int GroupMaxSize { get; set; } = 4;
    public bool AllowStudentGroupFormation { get; set; } = true;
    public bool IsSystemTemplate { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser? Instructor { get; set; }
}