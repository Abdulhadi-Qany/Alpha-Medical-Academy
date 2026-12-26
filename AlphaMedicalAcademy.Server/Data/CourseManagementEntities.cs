using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace AlphaMedicalAcademy.Server.Data;

public enum CourseType
{
    SelfPaced,
    CohortBased,
    Live,
    Hybrid
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CourseOwnership
{
    Individual,
    Institutional,
    Collaborative
}

public sealed class CourseInstructor
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid InstructorUserId { get; set; }

    public InstructorRole Role { get; set; } = InstructorRole.Primary;

    public bool IsCourseOwner { get; set; }

    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public ApplicationUser Instructor { get; set; } = null!;
}

public enum InstructorRole
{
    Primary,
    CoInstructor,
    TeachingAssistant
}

public sealed class CourseSubcategory
{
    public Guid Id { get; set; }

    public Guid CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NameFa { get; set; } = string.Empty;

    public string NamePs { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string DescriptionFa { get; set; } = string.Empty;

    public string DescriptionPs { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; } = false;

    public int DisplayOrder { get; set; }

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseCategory Category { get; set; } = null!;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public sealed class CourseAcademicProgram
{
    public Guid Id { get; set; }

    public Guid DepartmentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NameFa { get; set; } = string.Empty;

    public string NamePs { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string DescriptionFa { get; set; } = string.Empty;

    public string DescriptionPs { get; set; } = string.Empty;

    public string? ProgramImageUrl { get; set; }

    public int DurationYears { get; set; }

    public int TotalCredits { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; } = false;

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public int DisplayOrder { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Department Department { get; set; } = null!;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public sealed class CoursePrerequisite
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public PrerequisiteType Type { get; set; }

    public Guid? RequiredCourseId { get; set; }

    public string? RequiredCertification { get; set; }

    public string? RequiredKnowledge { get; set; }

    public bool IsMandatory { get; set; } = true;

    public Course Course { get; set; } = null!;

    public Course? RequiredCourse { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PrerequisiteType
{
    Course,
    Certification,
    Knowledge
}

public sealed class CourseWaitlist
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid StudentUserId { get; set; }

    public int Position { get; set; }

    public DateTimeOffset JoinedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? NotifiedAtUtc { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public WaitlistStatus Status { get; set; } = WaitlistStatus.Waiting;

    public Course Course { get; set; } = null!;

    public ApplicationUser Student { get; set; } = null!;
}

public enum WaitlistStatus
{
    Waiting,
    Notified,
    Enrolled,
    Expired,
    Cancelled
}

public enum CourseReviewStatus
{
    Published,
    UnderReview,
    Hidden,
    Removed
}

public sealed class CourseReview
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid StudentUserId { get; set; }

    public int Rating { get; set; }

    public string? Title { get; set; }

    public string? Comment { get; set; }

    public bool IsVerifiedPurchase { get; set; }

    public bool IsAnonymous { get; set; }

    public CourseReviewStatus Status { get; set; } = CourseReviewStatus.Published;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public Course Course { get; set; } = null!;

    public ApplicationUser Student { get; set; } = null!;
}

public sealed class CourseStatusHistory
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public CourseStatus FromStatus { get; set; }

    public CourseStatus ToStatus { get; set; }

    public string? Reason { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public DateTimeOffset ChangedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public ApplicationUser? ChangedBy { get; set; }
}

public sealed class CourseCompletionSettings
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public bool RequireAllLessons { get; set; } = true;

    public bool RequireAllAssessments { get; set; } = true;

    public int PassingScorePercent { get; set; } = 70;

    public bool RequireAttendance { get; set; }

    public int MinimumAttendancePercent { get; set; } = 80;

    public bool CertificateEligible { get; set; } = true;

    public string? CertificateTemplateId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;
}

public sealed class CourseCurriculumItem
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public CurriculumItemType Type { get; set; }

    public Guid? SectionId { get; set; }

    public Guid? LessonId { get; set; }

    public Guid? AssessmentId { get; set; }

    public Guid? AssignmentId { get; set; }

    public int Position { get; set; }

    public bool IsRequired { get; set; } = true;

    public int EstimatedMinutes { get; set; }

    public Course Course { get; set; } = null!;

    // Navigation properties loaded manually to avoid FK cascade cycles
    [NotMapped]
    public CourseSection? Section { get; set; }

    [NotMapped]
    public CourseLesson? Lesson { get; set; }

    [NotMapped]
    public LessonAssessment? Assessment { get; set; }

    [NotMapped]
    public CourseAssignment? Assignment { get; set; }
}

public enum CurriculumItemType
{
    Lesson,
    Assessment,
    Assignment,
    PracticalActivity
}

public sealed class CourseRevision
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid ChangedByUserId { get; set; }

    public DateTimeOffset ChangedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public string ChangeType { get; set; } = string.Empty;

    public string? FieldName { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public string? ChangeSummary { get; set; }

    public Course Course { get; set; } = null!;

    public ApplicationUser ChangedBy { get; set; } = null!;
}

public enum CourseSubmissionStatus
{
    Submitted,
    UnderInitialReview,
    UnderAcademicReview,
    RevisionRequested,
    Resubmitted,
    Approved,
    Rejected
}

public sealed class CourseSubmission
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int VersionNumber { get; set; } = 1;
    public Guid SubmittedByInstructorId { get; set; }
    public ApplicationUser SubmittedBy { get; set; } = null!;
    public Guid? ReviewerId { get; set; }
    public ApplicationUser? Reviewer { get; set; }
    public CourseSubmissionStatus Status { get; set; } = CourseSubmissionStatus.Submitted;
    public string? RevisionSummary { get; set; }
    public string? ReviewDecision { get; set; }
    public string? ReviewerComments { get; set; }
    public DateTimeOffset SubmittedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public ICollection<CourseReviewComment> ReviewComments { get; set; } = new List<CourseReviewComment>();
}

public sealed class CourseReviewComment
{
    public Guid Id { get; set; }
    public Guid CourseSubmissionId { get; set; }
    public CourseSubmission CourseSubmission { get; set; } = null!;
    public Guid ReviewerId { get; set; }
    public ApplicationUser Reviewer { get; set; } = null!;
    public string? CourseField { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string RequestedAction { get; set; } = "Review";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ResolvedAtUtc { get; set; }
}

public sealed class CourseCurriculumTopic
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid? SectionId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Position { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public CourseSection? Section { get; set; }
}

public sealed class CourseCurriculumMilestone
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public MilestoneType Type { get; set; }

    public Guid? RelatedItemId { get; set; }

    public int Position { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;
}

public enum MilestoneType
{
    LearningObjective,
    Assessment,
    Project,
    Certification,
    LiveSession
}

public sealed class SearchSynonym
{
    public Guid Id { get; set; }

    public string Term { get; set; } = string.Empty;

    public string Synonym { get; set; } = string.Empty;

    public bool IsBidirectional { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CourseFaq
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;
}