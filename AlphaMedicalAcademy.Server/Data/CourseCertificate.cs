namespace AlphaMedicalAcademy.Server.Data;

public enum CertificateType
{
    Completion,
    Achievement,
    Mastery,
    Participation,
    ProfessionalDevelopment
}

public sealed class CourseCertificate
{
    public Guid Id { get; set; }

    public Guid EnrollmentId { get; set; }

    public string CertificateNumber { get; set; } = string.Empty;

    // Secure, high-entropy code required for public verification. Null only for legacy rows.
    public string? VerificationCode { get; set; }

    // Unguessable public verification token. Null only for legacy rows.
    public string? VerificationToken { get; set; }

    // Storage key for the persisted issued PDF, when available.
    public string? PdfStorageKey { get; set; }

    public string RecipientName { get; set; } = string.Empty;

    public string CourseTitle { get; set; } = string.Empty;

    public string? InstructorName { get; set; }

    public DateTimeOffset? CompletionDateUtc { get; set; }

    public DateTimeOffset IssuedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CertificateStatus Status { get; set; } = CertificateStatus.Issued;

    public CertificateType CertificateType { get; set; } = CertificateType.Completion;

    public decimal LearningHours { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public string? RevocationReason { get; set; }

    public Guid? RevokedByUserId { get; set; }

    public Guid? TemplateId { get; set; }

    public int VerificationCount { get; set; }

    public DateTimeOffset? LastVerifiedAtUtc { get; set; }

    public bool IsReissued { get; set; }

    public Guid? ReissuedFromCertificateId { get; set; }

    // Correction workflow
    public bool IsCorrected { get; set; }

    public string? CorrectionReason { get; set; }

    public Guid? CorrectedFromCertificateId { get; set; }

    public DateTimeOffset? CorrectedAtUtc { get; set; }

    public Guid? CorrectedByUserId { get; set; }

    public Enrollment Enrollment { get; set; } = null!;

    public CertificateTemplate? Template { get; set; }

    public ICollection<CertificateVerificationLog> VerificationLogs { get; set; } = new List<CertificateVerificationLog>();
}