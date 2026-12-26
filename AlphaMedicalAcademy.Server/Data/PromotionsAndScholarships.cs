namespace AlphaMedicalAcademy.Server.Data;

public enum CouponType
{
    Percentage,
    FixedAmount
}

public enum CouponScope
{
    All,
    Course,
    Category,
    Membership
}

public enum CampaignStatus
{
    Draft,
    Scheduled,
    Active,
    Paused,
    Completed,
    Cancelled,
    Failed
}

public enum ScholarshipType
{
    Full,
    Partial
}

public enum ScholarshipStatus
{
    Draft,
    Active,
    Closed
}

public enum ScholarshipApplicationStatus
{
    Submitted,
    UnderReview,
    Approved,
    Rejected,
    Withdrawn
}

public enum OrganizationType
{
    Hospital,
    MedicalInstitution,
    University,
    TrainingOrganization,
    Other
}

public enum OrganizationStatus
{
    Active,
    Suspended
}

public enum OrganizationMemberStatus
{
    Active,
    Revoked
}

// A discount code. Scope + joins decide which products it applies to; limits decide who may use it.
public sealed class Coupon
{
    public Guid Id { get; set; }

    public Guid? InstructorProfileId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? InternalNotes { get; set; }

    public bool IsArchived { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public string Code { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public CouponType Type { get; set; } = CouponType.Percentage;

    public decimal Value { get; set; }

    public string Currency { get; set; } = "USD";

    public CouponScope Scope { get; set; } = CouponScope.All;

    public decimal MinPurchaseAmount { get; set; }

    public decimal? MaxDiscountAmount { get; set; }

    public DateTimeOffset? StartsAtUtc { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    // Total redemptions allowed across all users (null = unlimited).
    public int? UsageLimit { get; set; }

    // Redemptions allowed per user (defaults to 1).
    public int PerUserLimit { get; set; } = 1;

    public bool FirstPurchaseOnly { get; set; }

    // Required when Scope = Membership.
    public Guid? MembershipPlanId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<CouponCourse> Courses { get; set; } = new List<CouponCourse>();

    public ICollection<CouponCategory> Categories { get; set; } = new List<CouponCategory>();

    public ICollection<CouponRedemption> Redemptions { get; set; } = new List<CouponRedemption>();
}

public sealed class CouponCourse
{
    public Guid Id { get; set; }
    public Guid CouponId { get; set; }
    public Guid CourseId { get; set; }
    public Coupon Coupon { get; set; } = null!;
    public Course Course { get; set; } = null!;
}

public sealed class CouponCategory
{
    public Guid Id { get; set; }
    public Guid CouponId { get; set; }
    public Guid CategoryId { get; set; }
    public Coupon Coupon { get; set; } = null!;
    public CourseCategory Category { get; set; } = null!;
}

// One row per redemption; enforces usage and per-user limits.
public sealed class CouponRedemption
{
    public Guid Id { get; set; }
    public Guid CouponId { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid? OrderId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTimeOffset RedeemedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Coupon Coupon { get; set; } = null!;
}

// A time-boxed promotion that applies an automatic discount to eligible products.
public sealed class Campaign
{
    public Guid Id { get; set; }

    public Guid? InstructorProfileId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTimeOffset StartsAtUtc { get; set; }

    public DateTimeOffset EndsAtUtc { get; set; }

    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;

    public CouponType DiscountType { get; set; } = CouponType.Percentage;

    public decimal DiscountValue { get; set; }

    public string Currency { get; set; } = "USD";

    public decimal MinPurchaseAmount { get; set; }

    public Guid? CouponId { get; set; }

    public string Objective { get; set; } = string.Empty;

    public string Type { get; set; } = "Direct";

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<CampaignCourse> Courses { get; set; } = new List<CampaignCourse>();

    public ICollection<CampaignCategory> Categories { get; set; } = new List<CampaignCategory>();
}

public sealed class CampaignCourse
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public Guid CourseId { get; set; }
    public Campaign Campaign { get; set; } = null!;
    public Course Course { get; set; } = null!;
}

public sealed class CampaignCategory
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public Guid CategoryId { get; set; }
    public Campaign Campaign { get; set; } = null!;
    public CourseCategory Category { get; set; } = null!;
}

// A financial-assistance programme that covers some or all of the cost of its courses.
public sealed class Scholarship
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public ScholarshipType Type { get; set; } = ScholarshipType.Partial;

    // Percentage of the price covered (100 for a full scholarship).
    public decimal CoveragePercent { get; set; } = 100m;

    public string Currency { get; set; } = "USD";

    public string EligibilityCriteriaJson { get; set; } = "[]";

    public int DurationMonths { get; set; } = 6;

    public DateTimeOffset StartsAtUtc { get; set; }

    public DateTimeOffset EndsAtUtc { get; set; }

    public ScholarshipStatus Status { get; set; } = ScholarshipStatus.Draft;

    public bool ApplicationOpen { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ScholarshipCourse> Courses { get; set; } = new List<ScholarshipCourse>();

    public ICollection<ScholarshipApplication> Applications { get; set; } = new List<ScholarshipApplication>();
}

public sealed class ScholarshipCourse
{
    public Guid Id { get; set; }
    public Guid ScholarshipId { get; set; }
    public Guid CourseId { get; set; }
    public Scholarship Scholarship { get; set; } = null!;
    public Course Course { get; set; } = null!;
}

public sealed class ScholarshipApplication
{
    public Guid Id { get; set; }

    public Guid ScholarshipId { get; set; }

    public Guid StudentUserId { get; set; }

    public ScholarshipApplicationStatus Status { get; set; } = ScholarshipApplicationStatus.Submitted;

    public string Statement { get; set; } = string.Empty;

    // JSON array of { name, url } describing supporting documents.
    public string SupportingDocumentsJson { get; set; } = "[]";

    // JSON object of eligibility answers.
    public string EligibilityAnswersJson { get; set; } = "{}";

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public string? DecisionNotes { get; set; }

    // Percentage actually awarded (may be lower than the scholarship's coverage).
    public decimal? AwardedPercent { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Scholarship Scholarship { get; set; } = null!;

    public ApplicationUser Student { get; set; } = null!;
}

// A hospital, university, or training organisation that sponsors access for its members.
public sealed class Organization
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public OrganizationType Type { get; set; } = OrganizationType.Hospital;

    public string ContactEmail { get; set; } = string.Empty;

    public OrganizationStatus Status { get; set; } = OrganizationStatus.Active;

    // Maximum number of members that may be allocated (null = unlimited).
    public int? AllocatedSeats { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<OrganizationMember> Members { get; set; } = new List<OrganizationMember>();

    public ICollection<OrganizationCourse> Courses { get; set; } = new List<OrganizationCourse>();
}

public sealed class OrganizationMember
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid StudentUserId { get; set; }
    public OrganizationMemberStatus Status { get; set; } = OrganizationMemberStatus.Active;
    public DateTimeOffset JoinedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Organization Organization { get; set; } = null!;
    public ApplicationUser Student { get; set; } = null!;
}

public sealed class OrganizationCourse
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid CourseId { get; set; }
    public Organization Organization { get; set; } = null!;
    public Course Course { get; set; } = null!;
}