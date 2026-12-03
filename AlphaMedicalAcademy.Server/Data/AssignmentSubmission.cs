namespace AlphaMedicalAcademy.Server.Data;

public enum AssignmentSubmissionStatus
{
    NotStarted,
    Draft,
    Submitted,
    Late,
    UnderReview,
    Graded,
    ReturnedForRevision,
    Rejected
}

public sealed class AssignmentSubmission
{
    public Guid Id { get; set; }

    public Guid AssignmentId { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid? GroupId { get; set; }

    public int AttemptNumber { get; set; }

    public string Text { get; set; } = string.Empty;

    public string? ExternalUrl { get; set; }

    public AssignmentSubmissionStatus Status { get; set; }

    public bool IsLate { get; set; }

    public int? Score { get; set; }

    public string? Feedback { get; set; }

    // JSON map of rubric criterion id -> awarded points.
    public string? RubricScoresJson { get; set; }

    public DateTimeOffset SubmittedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public Guid? ReviewerUserId { get; set; }

    public CourseAssignment Assignment { get; set; } = null!;

    public ApplicationUser Student { get; set; } = null!;

    public AssignmentGroup? Group { get; set; }

    public ApplicationUser? Reviewer { get; set; }

    public ICollection<AssignmentAttachment> Attachments { get; set; } = new List<AssignmentAttachment>();
}

public sealed class AssignmentAttachment
{
    public Guid Id { get; set; }

    public Guid SubmissionId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    // Absolute path to the file in private (non-public) storage.
    public string StoredPath { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public AssignmentSubmission Submission { get; set; } = null!;
}