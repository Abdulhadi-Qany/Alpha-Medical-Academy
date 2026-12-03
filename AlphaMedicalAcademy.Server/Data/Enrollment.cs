namespace AlphaMedicalAcademy.Server.Data;

public enum EnrollmentStatus
{
    NotStarted,
    Pending,
    Active,
    Completed,
    Suspended,
    Cancelled,
    Expired,
    Refunded
}

public enum EnrollmentMethod
{
    Free,
    Paid,
    Subscription,
    Scholarship,
    InstitutionSponsored,
    Administrator,
    InvitationOnly
}

public sealed class Enrollment
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid CourseId { get; set; }

    public DateTimeOffset EnrolledAtUtc { get; set; }

    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Active;

    public EnrollmentMethod Method { get; set; } = EnrollmentMethod.Free;

    public DateTimeOffset? ActivatedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public DateTimeOffset? SuspendedAtUtc { get; set; }

    public DateTimeOffset? CancelledAtUtc { get; set; }

    public DateTimeOffset? ExpiredAtUtc { get; set; }

    public DateTimeOffset? RefundedAtUtc { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public decimal AmountPaid { get; set; }

    public string Currency { get; set; } = "USD";

    public string? SubscriptionId { get; set; }

    public string? InvitationToken { get; set; }

    public Guid? SponsorUserId { get; set; }

    public string? ScholarshipReference { get; set; }

    public string? CourseVersion { get; set; }

    public bool TermsAccepted { get; set; }

    public DateTimeOffset? TermsAcceptedAtUtc { get; set; }

    public string? TransactionReference { get; set; }

    public DateTimeOffset LastModifiedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public Course Course { get; set; } = null!;

    public ApplicationUser? Sponsor { get; set; }

    public ICollection<EnrollmentStatusHistory> StatusHistory { get; set; } = new List<EnrollmentStatusHistory>();
}