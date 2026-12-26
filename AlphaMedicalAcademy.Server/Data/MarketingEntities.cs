namespace AlphaMedicalAcademy.Server.Data;

public enum MarketingEventType
{
    CoursePageVisit,
    CourseDetailInteraction,
    CheckoutStarted,
    CouponApplied,
    PaymentCompleted,
    EnrollmentCreated
}

public enum MarketingAttributionSource
{
    Direct,
    Organic,
    Campaign,
    Referral,
    Unknown
}

public sealed class CoursePricingHistory
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public decimal PreviousPrice { get; set; }
    public decimal NewPrice { get; set; }
    public decimal? PreviousDiscountPrice { get; set; }
    public decimal? NewDiscountPrice { get; set; }
    public string Currency { get; set; } = "USD";
    public string Reason { get; set; } = string.Empty;
    public Guid ChangedByUserId { get; set; }
    public DateTimeOffset ChangedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public bool ApprovalRequired { get; set; }
    public string ApprovalStatus { get; set; } = "Applied";
    public Course Course { get; set; } = null!;
    public ApplicationUser ChangedBy { get; set; } = null!;
}

public sealed class MarketingEvent
{
    public Guid Id { get; set; }
    public MarketingEventType EventType { get; set; }
    public Guid? CourseId { get; set; }
    public Guid? CampaignId { get; set; }
    public Guid? CouponId { get; set; }
    public Guid? StudentUserId { get; set; }
    public MarketingAttributionSource AttributionSource { get; set; } = MarketingAttributionSource.Unknown;
    public string? SourceParameter { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course? Course { get; set; }
    public Campaign? Campaign { get; set; }
    public Coupon? Coupon { get; set; }
    public ApplicationUser? Student { get; set; }
}

public sealed class CourseLandingPageMetadata
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string? SeoTitle { get; set; }
    public string? MetaDescription { get; set; }
    public string? CanonicalUrl { get; set; }
    public string? SearchKeywords { get; set; }
    public string? SocialTitle { get; set; }
    public string? SocialDescription { get; set; }
    public string? SocialPreviewImageUrl { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course Course { get; set; } = null!;
}

public sealed class InstructorMarketingPreference
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public string DefaultTimezone { get; set; } = "UTC";
    public string DefaultCurrency { get; set; } = "USD";
    public bool CouponNotificationsEnabled { get; set; } = true;
    public bool CampaignNotificationsEnabled { get; set; } = true;
    public string? DefaultTrackingParameters { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
}
