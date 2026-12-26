using System.Text.Json.Serialization;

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
    public string? CoverImageUrl { get; set; }
    public string? PreferredName { get; set; }
    public string? City { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public string? CanonicalUrl { get; set; }
    public string? OpenGraphImageUrl { get; set; }
    public string? PublicVisibilityJson { get; set; }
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

    // Module 03 — private/public professional portfolio.
    public string? ProfessionalTitle { get; set; }
    public string? CurrentAcademicPosition { get; set; }
    public string? ProfessionalDesignation { get; set; }
    public string? PrimarySpecialization { get; set; }
    public string? SecondarySpecializationsJson { get; set; }
    public string? CurrentInstitution { get; set; }
    public string? ProfessionalMission { get; set; }
    public string? CareerOverview { get; set; }
    public string? ClinicalInterestsJson { get; set; }
    public string? AcademicInterestsJson { get; set; }
    public string? ResearchInterestsJson { get; set; }
    public int? YearsOfExperience { get; set; }
    public string? CountryOfPractice { get; set; }
    public string? ShortIntroduction { get; set; }
    public string? ShortIntroductionFa { get; set; }
    public string? ShortIntroductionPs { get; set; }
    public string? BioFa { get; set; }
    public string? BioPs { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public InstructorProfilePublicationState PublicationState { get; set; } = InstructorProfilePublicationState.Draft;
    public bool IsVerified { get; set; }
    public string? VerificationNotes { get; set; }
    public Guid? VerifiedByUserId { get; set; }
    public ApplicationUser? VerifiedBy { get; set; }
    public DateTimeOffset? VerifiedAtUtc { get; set; }
    public DateTimeOffset? SubmittedForReviewAtUtc { get; set; }
    public Guid? PreviousApprovedRevisionId { get; set; }
    public string? ConcurrencyStamp { get; set; }
    public string? SlugRedirectFrom { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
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
    public ICollection<InstructorResearchInterest> ResearchInterests { get; set; } = new List<InstructorResearchInterest>();
    public ICollection<InstructorPublication> Publications { get; set; } = new List<InstructorPublication>();
    public ICollection<InstructorAchievement> Achievements { get; set; } = new List<InstructorAchievement>();
    public ICollection<InstructorTeachingExperience> TeachingExperiences { get; set; } = new List<InstructorTeachingExperience>();
    public ICollection<InstructorLanguage> Languages { get; set; } = new List<InstructorLanguage>();
    public ICollection<InstructorExternalLink> ExternalLinks { get; set; } = new List<InstructorExternalLink>();
    public ICollection<InstructorProfileRevision> Revisions { get; set; } = new List<InstructorProfileRevision>();
    public ICollection<InstructorProfileAnalytics> Analytics { get; set; } = new List<InstructorProfileAnalytics>();
    public ICollection<InstructorEducation> Educations { get; set; } = new List<InstructorEducation>();
    public ICollection<InstructorExperience> Experiences { get; set; } = new List<InstructorExperience>();
    public ICollection<InstructorCertification> Certifications { get; set; } = new List<InstructorCertification>();
    public ICollection<InstructorSpecialization> Specializations { get; set; } = new List<InstructorSpecialization>();
    public ICollection<InstructorProfileVerification> Verifications { get; set; } = new List<InstructorProfileVerification>();
}

public enum InstructorProfilePublicationState
{
    Private,
    Draft,
    PendingReview,
    Published,
    Hidden,
    Suspended
}

public enum InstructorPortfolioModerationStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected,
    RequiresClarification
}

public sealed class InstructorResearchInterest
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Topic { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Department { get; set; }
    public string? KeywordsJson { get; set; }
    public string? ResearchFocus { get; set; }
    public bool CollaborationInterest { get; set; }
    public InstructorPortfolioModerationStatus Status { get; set; } = InstructorPortfolioModerationStatus.Draft;
    public bool IsPublic { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorPublication
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string PublicationType { get; set; } = string.Empty;
    public string? AuthorList { get; set; }
    public DateTimeOffset? PublicationDateUtc { get; set; }
    public string? JournalOrPublisher { get; set; }
    public string? Volume { get; set; }
    public string? Issue { get; set; }
    public string? PageRange { get; set; }
    public string? Doi { get; set; }
    public string? Pmid { get; set; }
    public string? Abstract { get; set; }
    public string? ExternalUrl { get; set; }
    public string? SupportingDocumentUrl { get; set; }
    public InstructorPortfolioModerationStatus Status { get; set; } = InstructorPortfolioModerationStatus.Draft;
    public bool IsPublic { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorAchievement
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string? IssuingOrganization { get; set; }
    public DateTimeOffset? AchievementDateUtc { get; set; }
    public string? Description { get; set; }
    public string? SupportingDocumentUrl { get; set; }
    public bool IsAcademyIssued { get; set; }
    public InstructorPortfolioModerationStatus Status { get; set; } = InstructorPortfolioModerationStatus.Submitted;
    public bool IsPublic { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorTeachingExperience
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Institution { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string? Position { get; set; }
    public string? TeachingLevel { get; set; }
    public string? Format { get; set; }
    public DateTimeOffset? StartDateUtc { get; set; }
    public DateTimeOffset? EndDateUtc { get; set; }
    public string? CourseOrProgram { get; set; }
    public string? Description { get; set; }
    public InstructorPortfolioModerationStatus Status { get; set; } = InstructorPortfolioModerationStatus.Draft;
    public bool IsPublic { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorLanguage
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string LanguageCode { get; set; } = "en";
    public string LanguageName { get; set; } = "English";
    public string Proficiency { get; set; } = "Intermediate";
    public bool IsTeachingLanguage { get; set; }
    public bool IsVerified { get; set; }
    public bool IsPublic { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorExternalLink
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Category { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public bool IsPublic { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorProfileRevision
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public int RevisionNumber { get; set; }
    public string SnapshotJson { get; set; } = "{}";
    public string ChangeSummary { get; set; } = string.Empty;
    public Guid? CreatedByUserId { get; set; }
    public ApplicationUser? CreatedBy { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorProfileAnalytics
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public DateTime DateUtc { get; set; }
    public int ProfileViews { get; set; }
    public int CourseClicks { get; set; }
    public int EnrollmentConversions { get; set; }
    public string? SectionViewsJson { get; set; }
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

public sealed class InstructorEducation
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Institution { get; set; } = string.Empty;
    public string Degree { get; set; } = string.Empty;
    public string FieldOfStudy { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public int? StartYear { get; set; }
    public int? GraduationYear { get; set; }
    public string? Description { get; set; }
    public string? SupportingDocumentUrl { get; set; }
    public bool IsPublic { get; set; } = true;
    public InstructorPortfolioModerationStatus VerificationStatus { get; set; } = InstructorPortfolioModerationStatus.Draft;
    public Guid? VerifiedByUserId { get; set; }
    public ApplicationUser? VerifiedBy { get; set; }
    public DateTimeOffset? VerifiedAtUtc { get; set; }
    public string? VerificationNotes { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorExperience
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Organization { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string? EmploymentType { get; set; }
    public string? Department { get; set; }
    public string? Location { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public bool CurrentlyWorking { get; set; }
    public string? Description { get; set; }
    public string? KeyResponsibilities { get; set; }
    public string? Achievements { get; set; }
    public string? SupportingDocumentUrl { get; set; }
    public bool IsPublic { get; set; } = true;
    public InstructorPortfolioModerationStatus VerificationStatus { get; set; } = InstructorPortfolioModerationStatus.Draft;
    public Guid? VerifiedByUserId { get; set; }
    public ApplicationUser? VerifiedBy { get; set; }
    public DateTimeOffset? VerifiedAtUtc { get; set; }
    public string? VerificationNotes { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorCertification
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string IssuingOrganization { get; set; } = string.Empty;
    public string? CredentialId { get; set; }
    public DateTimeOffset? IssueDate { get; set; }
    public DateTimeOffset? ExpirationDate { get; set; }
    public string? CredentialUrl { get; set; }
    public string? SupportingDocumentUrl { get; set; }
    public string? Description { get; set; }
    public bool IsPublic { get; set; } = true;
    public InstructorPortfolioModerationStatus VerificationStatus { get; set; } = InstructorPortfolioModerationStatus.Draft;
    public Guid? VerifiedByUserId { get; set; }
    public ApplicationUser? VerifiedBy { get; set; }
    public DateTimeOffset? VerifiedAtUtc { get; set; }
    public string? VerificationNotes { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Specialization
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameFa { get; set; }
    public string? NamePs { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DescriptionFa { get; set; }
    public string? DescriptionPs { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorSpecialization
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public Guid SpecializationId { get; set; }
    public Specialization Specialization { get; set; } = null!;
    public bool IsPrimary { get; set; }
    public int? YearsOfExperience { get; set; }
    public string? Description { get; set; }
    public string? EvidenceReference { get; set; }
    public InstructorPortfolioModerationStatus VerificationStatus { get; set; } = InstructorPortfolioModerationStatus.Draft;
    public Guid? VerifiedByUserId { get; set; }
    public ApplicationUser? VerifiedBy { get; set; }
    public DateTimeOffset? VerifiedAtUtc { get; set; }
    public string? VerificationNotes { get; set; }
    public bool IsPublic { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class InstructorProfileVerification
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public string VerificationCategory { get; set; } = string.Empty;
    public string ClaimedValue { get; set; } = string.Empty;
    public string? SupportingDocumentUrl { get; set; }
    public string? Notes { get; set; }
    public InstructorPortfolioModerationStatus Status { get; set; } = InstructorPortfolioModerationStatus.Submitted;
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTimeOffset SubmittedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}