namespace AlphaMedicalAcademy.Server.Data;

public enum CertificateStatus
{
    Issued,
    Revoked
}

public enum CertificateEligibilityType
{
    CourseCompletion,
    LessonCompletion,
    MinimumExaminationScore,
    AssignmentCompletion,
    Attendance,
    AdministrativeApproval,
    FeePayment
}

public enum CertificateVerificationResult
{
    Valid,
    Revoked,
    NotFound
}

public enum CertificateVerificationMethod
{
    QrCode,
    VerificationCode,
    PublicLink,
    Administration
}

// Reusable certificate design. Placement fields are free-form layout hints consumed by the PDF renderer.
public sealed class CertificateTemplate
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // Academy logo as a validated image data URL (png/jpeg/webp) or an absolute URL.
    public string? AcademyLogo { get; set; }

    // Multi-language support
    public string Heading { get; set; } = "Certificate of Completion";
    public string? HeadingFa { get; set; }
    public string? HeadingPs { get; set; }

    public string? Subheading { get; set; }
    public string? SubheadingFa { get; set; }
    public string? SubheadingPs { get; set; }

    public string? InstructorDetails { get; set; }
    public string? InstructorDetailsFa { get; set; }
    public string? InstructorDetailsPs { get; set; }

    // Language and RTL support
    public string Language { get; set; } = "en"; // en, fa, ps
    public bool IsRtl { get; set; }

    // JSON blob describing the visual design (colors, fonts, layout regions).
    public string TemplateDesignJson { get; set; } = "{}";

    public string StudentNamePlacement { get; set; } = "center";

    public string CourseTitlePlacement { get; set; } = "center";

    public string CompletionDatePlacement { get; set; } = "bottom";

    public string CertificateNumberPlacement { get; set; } = "bottom-right";

    // JSON array of signature blocks: [{ "name": "...", "title": "...", "image": "data:..." }].
    public string SignatureFieldsJson { get; set; } = "[]";

    public string QrPlacement { get; set; } = "bottom-right";

    public string? BackgroundColor { get; set; } = "#ffffff";

    public string? BorderColor { get; set; } = "#0b3d91";

    public int BorderWidth { get; set; } = 2;

    public bool IsDefault { get; set; }

    // Versioning
    public int Version { get; set; } = 1;
    public Guid? PreviousVersionId { get; set; }
    public CertificateTemplate? PreviousVersion { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<CourseCertificate> Certificates { get; set; } = new List<CourseCertificate>();
    public ICollection<CertificateTemplate> Versions { get; set; } = new List<CertificateTemplate>();
}

// Configurable eligibility requirement. CourseId null = global default applied to every course.
public sealed class CertificateEligibilityRule
{
    public Guid Id { get; set; }

    public Guid? CourseId { get; set; }

    public CertificateEligibilityType RequirementType { get; set; }

    // Meaning depends on the type: minimum exam score %, attendance %, required lesson/assignment count, etc.
    public decimal Threshold { get; set; }

    public bool IsRequired { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course? Course { get; set; }
}

// Immutable audit trail of every verification attempt (public or administrative).
public sealed class CertificateVerificationLog
{
    public Guid Id { get; set; }

    public Guid? CertificateId { get; set; }

    public string CertificateNumber { get; set; } = string.Empty;

    public CertificateVerificationResult Result { get; set; }

    public CertificateVerificationMethod Method { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public DateTimeOffset VerifiedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseCertificate? Certificate { get; set; }
}

public enum AttendanceStatus
{
    Present,
    Absent,
    Excused,
    Late
}

public enum FeePaymentStatus
{
    Pending,
    Completed,
    Failed,
    Refunded
}

// Fee payment record for enrollment
public sealed class FeePayment
{
    public Guid Id { get; set; }

    public Guid EnrollmentId { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "USD";

    public FeePaymentStatus Status { get; set; } = FeePaymentStatus.Pending;

    public string? PaymentProvider { get; set; }

    public string? TransactionId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public string? Notes { get; set; }

    public Enrollment Enrollment { get; set; } = null!;
}

// Per-session attendance. Used by the "attendance" eligibility rule where applicable.
public sealed class AttendanceRecord
{
    public Guid Id { get; set; }

    public Guid EnrollmentId { get; set; }

    public DateTimeOffset SessionDateUtc { get; set; }

    public AttendanceStatus Status { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Enrollment Enrollment { get; set; } = null!;
}

// Explicit administrative approval required by the "administrative approval" eligibility rule.
public sealed class CertificateApproval
{
    public Guid Id { get; set; }

    public Guid EnrollmentId { get; set; }

    public Guid ApprovedByUserId { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset ApprovedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Enrollment Enrollment { get; set; } = null!;
}

public enum CompletionEvaluationStatus
{
    NotStarted,
    InProgress,
    RequirementsIncomplete,
    Eligible,
    PendingInstructorReview,
    PendingAdministratorApproval,
    Approved,
    CertificateIssued,
    NotEligible,
    Suspended
}

public sealed class CourseCompletionEvaluation
{
    public Guid Id { get; set; }
    public Guid EnrollmentId { get; set; }
    public CompletionEvaluationStatus Status { get; set; } = CompletionEvaluationStatus.RequirementsIncomplete;
    public decimal OverallProgressPercent { get; set; }
    public decimal? FinalScorePercent { get; set; }
    public decimal? AttendancePercent { get; set; }
    public string OutstandingRequirementsJson { get; set; } = "[]";
    public string SourceDataJson { get; set; } = "{}";
    public DateTimeOffset EvaluatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Enrollment Enrollment { get; set; } = null!;
}

public sealed class CourseCompletionRuleHistory
{
    public Guid Id { get; set; }
    public Guid? CourseId { get; set; }
    public string RequirementType { get; set; } = string.Empty;
    public decimal Threshold { get; set; }
    public bool IsRequired { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public Guid ChangedByUserId { get; set; }
    public DateTimeOffset ChangedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string? ChangeReason { get; set; }
    public Course? Course { get; set; }
    public ApplicationUser ChangedBy { get; set; } = null!;
}

public sealed class CertificateAuditLog
{
    public Guid Id { get; set; }
    public Guid? CertificateId { get; set; }
    public Guid? EnrollmentId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public CourseCertificate? Certificate { get; set; }
    public Enrollment? Enrollment { get; set; }
    public ApplicationUser Actor { get; set; } = null!;
}