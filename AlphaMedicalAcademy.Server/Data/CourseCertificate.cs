namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseCertificate
{
    public Guid Id { get; set; }

    public Guid EnrollmentId { get; set; }

    public string CertificateNumber { get; set; } = string.Empty;

    // Secure, high-entropy code required for public verification. Null only for legacy rows.
    public string? VerificationCode { get; set; }

    public string RecipientName { get; set; } = string.Empty;

    public string CourseTitle { get; set; } = string.Empty;

    public string? InstructorName { get; set; }

    public DateTimeOffset? CompletionDateUtc { get; set; }

    public DateTimeOffset IssuedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CertificateStatus Status { get; set; } = CertificateStatus.Issued;

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public string? RevocationReason { get; set; }

    public Guid? RevokedByUserId { get; set; }

    public Guid? TemplateId { get; set; }

    public int VerificationCount { get; set; }

    public DateTimeOffset? LastVerifiedAtUtc { get; set; }

    public bool IsReissued { get; set; }

    public Guid? ReissuedFromCertificateId { get; set; }

    public Enrollment Enrollment { get; set; } = null!;

    public CertificateTemplate? Template { get; set; }

    public ICollection<CertificateVerificationLog> VerificationLogs { get; set; } = new List<CertificateVerificationLog>();
}