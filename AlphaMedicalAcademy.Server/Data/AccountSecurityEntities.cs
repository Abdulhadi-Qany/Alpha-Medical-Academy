namespace AlphaMedicalAcademy.Server.Data;

public enum InstructorApplicationStatus
{
    Draft,
    Pending,
    Submitted,
    UnderInitialReview,
    UnderCredentialVerification,
    UnderReview,
    AdditionalInformationRequired,
    ResubmissionRequired,
    Approved,
    Rejected,
    Withdrawn
}

public enum InstructorApplicationDocumentStatus { Submitted, UnderReview, Verified, Rejected, RequiresClarification, Expired }
public enum InstructorCredentialVerificationStatus { Submitted, UnderReview, Verified, Rejected, Expired, RequiresClarification }
public enum InstructorApplicationReviewActionType
{
    Submitted,
    Resubmitted,
    Withdrawn,
    ReviewStarted,
    ReviewerAssigned,
    AdditionalInformationRequested,
    DocumentVerified,
    DocumentRejected,
    CredentialVerified,
    CredentialRejected,
    Approved,
    Rejected,
    InternalNote
}

public enum InstructorStatus { Active, Inactive, Suspended, OnLeave }

public enum RevenueShareType { FixedAmount, Percentage }

public sealed class InstructorApplication
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string CredentialsSummary { get; set; } = string.Empty;
    public string? EducationJson { get; set; }
    public string? ExperienceJson { get; set; }
    public string? CertificationsJson { get; set; }
    public string? SpecializationsJson { get; set; }
    public string? TeachingPhilosophy { get; set; }
    public string? PortfolioUrl { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? ResearchGateUrl { get; set; }
    public string? GoogleScholarUrl { get; set; }
    public string ApplicationReference { get; set; } = string.Empty;
    public string? DraftDataJson { get; set; }
    public string? ReviewStage { get; set; }
    public Guid? AssignedReviewerUserId { get; set; }
    public ApplicationUser? AssignedReviewer { get; set; }
    public DateTimeOffset? SubmittedAtUtc { get; set; }
    public DateTimeOffset? ResubmittedAtUtc { get; set; }
    public DateTimeOffset? WithdrawnAtUtc { get; set; }
    public int RevisionNumber { get; set; } = 1;
    public string? ConcurrencyStamp { get; set; }
    public InstructorApplicationStatus Status { get; set; } = InstructorApplicationStatus.Pending;
    public string? ReviewNotes { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser? User { get; set; }
    public ICollection<InstructorApplicationDocument> Documents { get; set; } = new List<InstructorApplicationDocument>();
    public ICollection<InstructorApplicationReviewAction> ReviewActions { get; set; } = new List<InstructorApplicationReviewAction>();
    public ICollection<InstructorApplicationRevision> Revisions { get; set; } = new List<InstructorApplicationRevision>();
    public ICollection<InstructorApplicationCredential> Credentials { get; set; } = new List<InstructorApplicationCredential>();
    public ICollection<ApplicationConsentRecord> ConsentRecords { get; set; } = new List<ApplicationConsentRecord>();
}

public sealed class InstructorApplicationDocument
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public InstructorApplication Application { get; set; } = null!;
    public string DocumentType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public InstructorApplicationDocumentStatus Status { get; set; } = InstructorApplicationDocumentStatus.Submitted;
    public string? ReviewComments { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public DateTimeOffset UploadedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReplacedAtUtc { get; set; }
    public Guid? ReplacedByDocumentId { get; set; }
}

public sealed class InstructorApplicationCredential
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public InstructorApplication Application { get; set; } = null!;
    public Guid? DocumentId { get; set; }
    public InstructorApplicationDocument? Document { get; set; }
    public string CredentialType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string IssuingOrganization { get; set; } = string.Empty;
    public string? LicenseNumber { get; set; }
    public string? Jurisdiction { get; set; }
    public DateTimeOffset? IssueDateUtc { get; set; }
    public DateTimeOffset? ExpirationDateUtc { get; set; }
    public string? VerificationReference { get; set; }
    public string? VerificationMethod { get; set; }
    public string? VerificationEvidence { get; set; }
    public InstructorCredentialVerificationStatus Status { get; set; } = InstructorCredentialVerificationStatus.Submitted;
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public string? Explanation { get; set; }
}

public sealed class InstructorApplicationReviewAction
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public InstructorApplication Application { get; set; } = null!;
    public Guid ActorUserId { get; set; }
    public ApplicationUser Actor { get; set; } = null!;
    public InstructorApplicationReviewActionType ActionType { get; set; }
    public string? Message { get; set; }
    public string? Target { get; set; }
    public string? RequestedChangesJson { get; set; }
    public bool VisibleToApplicant { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorApplicationRevision
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public InstructorApplication Application { get; set; } = null!;
    public int RevisionNumber { get; set; }
    public string SnapshotJson { get; set; } = "{}";
    public Guid? CreatedByUserId { get; set; }
    public ApplicationUser? CreatedBy { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ApplicationConsentRecord
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public InstructorApplication Application { get; set; } = null!;
    public string PolicyType { get; set; } = string.Empty;
    public string PolicyVersion { get; set; } = string.Empty;
    public bool Accepted { get; set; }
    public DateTimeOffset AcceptedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string? IpAddress { get; set; }
}

public sealed class PasswordHistory
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser User { get; set; } = null!;
}

public sealed class SecurityAuditEvent
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? Detail { get; set; }
    public bool Succeeded { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class EmailChangeRequest
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string NewEmail { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public ApplicationUser User { get; set; } = null!;
}
