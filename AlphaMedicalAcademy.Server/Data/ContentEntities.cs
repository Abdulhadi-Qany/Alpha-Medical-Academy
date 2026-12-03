namespace AlphaMedicalAcademy.Server.Data;

public sealed class ContentPage
{
    public Guid Id { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Subtitle { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? HeroImageUrl { get; set; }

    public string? MetaTitle { get; set; }

    public string? MetaDescription { get; set; }

    public bool IsPublished { get; set; } = true;

    // When set, a background service flips IsPublished to true once this time elapses.
    public DateTimeOffset? PublishAtUtc { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset PublishedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class BlogPost
{
    public Guid Id { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Excerpt { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? CoverImageUrl { get; set; }

    public string AuthorName { get; set; } = string.Empty;

    public string Category { get; set; } = "Academy";

    public string? MetaTitle { get; set; }

    public string? MetaDescription { get; set; }

    public int ReadingMinutes { get; set; } = 5;

    public bool IsPublished { get; set; } = true;

    // When set, a background service flips IsPublished to true once this time elapses.
    public DateTimeOffset? PublishAtUtc { get; set; }

    public DateTimeOffset PublishedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Testimonial
{
    public Guid Id { get; set; }

    public string StudentName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public string Quote { get; set; } = string.Empty;

    public int Rating { get; set; } = 5;

    public string? AvatarUrl { get; set; }

    public bool IsPublished { get; set; } = true;

    public int SortOrder { get; set; }
}

public sealed class MembershipPlan
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Tagline { get; set; } = string.Empty;

    // Longer marketing/plan description shown on the plan comparison and admin screens.
    public string Description { get; set; } = string.Empty;

    public decimal MonthlyPrice { get; set; }

    public decimal? YearlyPrice { get; set; }

    public string Currency { get; set; } = "USD";

    public string FeaturesJson { get; set; } = "[]";

    // Free-text list of learning resources bundled with the plan (e.g. notes, libraries).
    public string LearningResourcesJson { get; set; } = "[]";

    // Number of days of free trial granted on first activation (0 = no trial).
    public int TrialDays { get; set; }

    // Maximum number of included courses a subscriber may access (null = unlimited).
    public int? AccessLimit { get; set; }

    // Whether subscribers of this plan are eligible for course completion certificates.
    public bool CertificateEligible { get; set; } = true;

    public bool IsFeatured { get; set; }

    public bool IsActive { get; set; } = true;

    // Lifecycle status; kept in sync with IsActive (Active => purchasable).
    public PlanStatus Status { get; set; } = PlanStatus.Active;

    public string CtaLabel { get; set; } = "Choose plan";

    public int SortOrder { get; set; }

    public ICollection<MembershipPlanCourse> IncludedCourses { get; set; } = new List<MembershipPlanCourse>();
}

public sealed class InstructorProfile
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Headline { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string Department { get; set; } = string.Empty;
    public string? SpecialtiesJson { get; set; }

    public string? EducationJson { get; set; }
    public string? ExperienceJson { get; set; }
    public string? CertificationsJson { get; set; }
    public string? TeachingPhilosophy { get; set; }
    public string? PortfolioUrl { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? ResearchGateUrl { get; set; }
    public string? GoogleScholarUrl { get; set; }
    public string? WebsiteUrl { get; set; }

    // Module 26 — Languages and Office Hours
    public string? LanguagesJson { get; set; }
    public string? OfficeHoursJson { get; set; }

    public InstructorStatus Status { get; set; } = InstructorStatus.Active;
    public bool IsPublished { get; set; } = true;
    public bool AcceptsStudents { get; set; } = true;

    public RevenueShareType RevenueShareType { get; set; } = RevenueShareType.Percentage;
    public decimal RevenueShareValue { get; set; } = 30m;
    public string RevenueShareCurrency { get; set; } = "USD";

    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<InstructorCourseAssignment> CourseAssignments { get; set; } = new List<InstructorCourseAssignment>();
    public ICollection<InstructorEarnings> Earnings { get; set; } = new List<InstructorEarnings>();
    public ICollection<InstructorPayout> Payouts { get; set; } = new List<InstructorPayout>();
}

public sealed class FaqItem
{
    public Guid Id { get; set; }

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public string Category { get; set; } = "General";

    public bool IsPublished { get; set; } = true;

    public int SortOrder { get; set; }
}

public sealed class SiteStat
{
    public Guid Id { get; set; }

    public string Label { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

public sealed class LearningBenefit
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Icon { get; set; } = "✦";

    public int SortOrder { get; set; }
}

public sealed class HowItWorksStep
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

public sealed class NewsletterSubscription
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ContactMessage
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}