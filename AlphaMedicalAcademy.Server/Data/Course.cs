using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AlphaMedicalAcademy.Server.Data;

public enum CourseStatus
{
    Draft,
    PendingReview,
    Approved,
    Published,
    Unpublished,
    Rejected,
    Archived
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CourseDifficulty
{
    Beginner,
    Intermediate,
    Advanced
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CourseVisibility
{
    Public,
    Private,
    Unlisted
}

public sealed class Course
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string ShortDescription { get; set; } = string.Empty;

    public string FullDescription { get; set; } = string.Empty;

    public string? TargetAudience { get; set; }

    public string? ThumbnailUrl { get; set; }

    public string? BannerUrl { get; set; }

    public string? PromotionalVideoUrl { get; set; }

    public string? Keywords { get; set; }

    public bool IsFeatured { get; set; }

    public bool IsEditLocked { get; set; }

    public Guid? EditLockedByUserId { get; set; }

    public DateTimeOffset? EditLockedAtUtc { get; set; }

    public string? EditLockReason { get; set; }

    public string? MetaTitle { get; set; }

    public string? MetaDescription { get; set; }

    public Guid DepartmentId { get; set; }

    public Guid CategoryId { get; set; }

    public Guid? SubcategoryId { get; set; }

    public Guid? AcademicProgramId { get; set; }

    public Guid? CourseTypeEntityId { get; set; }

    public Guid? InstructorUserId { get; set; }

    public CourseOwnership Ownership { get; set; } = CourseOwnership.Individual;

    public CourseDifficulty Difficulty { get; set; }

    public string Language { get; set; } = "en";

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public decimal? DiscountPrice { get; set; }

    public bool CertificateAvailable { get; set; }

    public CertificateType CertificateType { get; set; } = CertificateType.Completion;

    public decimal LearningHours { get; set; }

    public CourseStatus Status { get; set; } = CourseStatus.Draft;

    public CourseVisibility Visibility { get; set; } = CourseVisibility.Public;

    public DateTimeOffset? EnrollmentStartUtc { get; set; }

    public DateTimeOffset? EnrollmentEndUtc { get; set; }

    public DateTimeOffset? CourseStartUtc { get; set; }

    public DateTimeOffset? CourseEndUtc { get; set; }

    public int? MaxCapacity { get; set; }

    public string Version { get; set; } = "1.0";

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? PublishedAtUtc { get; set; }

    public DateTimeOffset? UnpublishedAtUtc { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public string? RejectionReason { get; set; }

    public string? ReviewerComments { get; set; }

    public Department Department { get; set; } = null!;

    public CourseCategory Category { get; set; } = null!;

    public CourseSubcategory? Subcategory { get; set; }

    public CourseAcademicProgram? AcademicProgram { get; set; }

    public CourseTypeEntity? CourseType { get; set; }

    public ApplicationUser? Instructor { get; set; }

    public ApplicationUser? ReviewedBy { get; set; }

    public ICollection<CourseLearningObjective> LearningObjectives { get; set; } = new List<CourseLearningObjective>();

    public ICollection<CourseSection> Sections { get; set; } = new List<CourseSection>();

    public ICollection<CourseInstructor> Instructors { get; set; } = new List<CourseInstructor>();

    public ICollection<CoursePrerequisite> Prerequisites { get; set; } = new List<CoursePrerequisite>();

    public ICollection<CourseReview> Reviews { get; set; } = new List<CourseReview>();

    public ICollection<CourseStatusHistory> StatusHistory { get; set; } = new List<CourseStatusHistory>();

    public CourseCompletionSettings? CompletionSettings { get; set; }

    public ICollection<CourseCurriculumItem> CurriculumItems { get; set; } = new List<CourseCurriculumItem>();

    public ICollection<CourseRevision> Revisions { get; set; } = new List<CourseRevision>();
    public ICollection<CourseSubmission> Submissions { get; set; } = new List<CourseSubmission>();

    public ICollection<CourseCurriculumTopic> Topics { get; set; } = new List<CourseCurriculumTopic>();

    public ICollection<CourseCurriculumMilestone> Milestones { get; set; } = new List<CourseCurriculumMilestone>();

    public ICollection<CourseTag> CourseTags { get; set; } = new List<CourseTag>();

    public ICollection<CourseFaq> Faqs { get; set; } = new List<CourseFaq>();

    public ICollection<CourseWaitlist> Waitlist { get; set; } = new List<CourseWaitlist>();
}
