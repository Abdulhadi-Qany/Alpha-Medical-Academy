using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaMedicalAcademy.Server.Data;

public enum CourseStatus
{
    Draft,
    PendingReview,
    Approved,
    Published,
    Rejected,
    Archived
}

public enum CourseDifficulty
{
    Beginner,
    Intermediate,
    Advanced
}

public sealed class Course
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string ShortDescription { get; set; } = string.Empty;

    public string FullDescription { get; set; } = string.Empty;

    public string? ThumbnailUrl { get; set; }

    public string? PromotionalVideoUrl { get; set; }

    public string? Keywords { get; set; }

    public bool IsFeatured { get; set; }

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

    public CourseStatus Status { get; set; } = CourseStatus.Draft;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? PublishedAtUtc { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public string? RejectionReason { get; set; }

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
}
