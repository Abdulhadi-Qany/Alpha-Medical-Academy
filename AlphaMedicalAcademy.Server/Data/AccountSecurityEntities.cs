namespace AlphaMedicalAcademy.Server.Data;

public enum InstructorApplicationStatus { Pending, UnderReview, Approved, Rejected, RequiresChanges }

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
    public InstructorApplicationStatus Status { get; set; } = InstructorApplicationStatus.Pending;
    public string? ReviewNotes { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser? User { get; set; }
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
