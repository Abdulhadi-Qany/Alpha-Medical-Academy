namespace AlphaMedicalAcademy.Server.Data;

public enum CourseReviewResponseStatus
{
    Draft,
    Published,
    Withdrawn
}

public enum CourseReviewResponseVisibility
{
    Public,
    Private,
    Internal
}

public enum FeedbackSurveyStatus
{
    Draft,
    Scheduled,
    Published,
    Closed,
    Archived
}

public enum FeedbackQuestionType
{
    SingleChoice,
    MultipleChoice,
    Rating,
    LinearScale,
    ShortText,
    LongText,
    YesNo
}

public enum FeedbackSuggestionStatus
{
    Submitted,
    UnderReview,
    Accepted,
    Declined,
    Converted
}

public enum ImprovementPriority
{
    Low,
    Normal,
    High,
    Critical
}

public enum ImprovementStatus
{
    Proposed,
    Approved,
    Planned,
    InProgress,
    Completed,
    Deferred,
    Rejected
}

public enum FeedbackAttentionPriority
{
    Normal,
    High,
    Critical
}

public enum FeedbackAttentionStatus
{
    Open,
    Assigned,
    Escalated,
    Resolved
}

public sealed class CourseReviewResponse
{
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public Guid InstructorUserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public CourseReviewResponseVisibility Visibility { get; set; } = CourseReviewResponseVisibility.Public;
    public CourseReviewResponseStatus Status { get; set; } = CourseReviewResponseStatus.Published;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public CourseReview Review { get; set; } = null!;
    public ApplicationUser Instructor { get; set; } = null!;
}

public sealed class FeedbackCategory
{
    public Guid Id { get; set; }
    public Guid? CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course? Course { get; set; }
}

public sealed class CourseReviewCategoryAssignment
{
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public Guid CategoryId { get; set; }
    public string ClassificationSource { get; set; } = "Manual";
    public Guid? AssignedByUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public CourseReview Review { get; set; } = null!;
    public FeedbackCategory Category { get; set; } = null!;
    public ApplicationUser? AssignedBy { get; set; }
}

public sealed class CourseEvaluationSurvey
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid CreatedByInstructorUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public FeedbackSurveyStatus Status { get; set; } = FeedbackSurveyStatus.Draft;
    public bool IsAnonymous { get; set; } = true;
    public DateTimeOffset? OpensAtUtc { get; set; }
    public DateTimeOffset? ClosesAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course Course { get; set; } = null!;
    public ApplicationUser CreatedByInstructor { get; set; } = null!;
    public ICollection<CourseEvaluationQuestion> Questions { get; set; } = new List<CourseEvaluationQuestion>();
    public ICollection<CourseEvaluationResponse> Responses { get; set; } = new List<CourseEvaluationResponse>();
}

public sealed class CourseEvaluationQuestion
{
    public Guid Id { get; set; }
    public Guid SurveyId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public FeedbackQuestionType QuestionType { get; set; } = FeedbackQuestionType.LongText;
    public bool IsRequired { get; set; } = true;
    public int DisplayOrder { get; set; }
    public string ConfigurationJson { get; set; } = "{}";
    public CourseEvaluationSurvey Survey { get; set; } = null!;
}

public sealed class CourseEvaluationResponse
{
    public Guid Id { get; set; }
    public Guid SurveyId { get; set; }
    public Guid? StudentUserId { get; set; }
    public DateTimeOffset SubmittedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public bool IsComplete { get; set; } = true;
    public CourseEvaluationSurvey Survey { get; set; } = null!;
    public ApplicationUser? Student { get; set; }
    public ICollection<CourseEvaluationAnswer> Answers { get; set; } = new List<CourseEvaluationAnswer>();
}

public sealed class CourseEvaluationAnswer
{
    public Guid Id { get; set; }
    public Guid ResponseId { get; set; }
    public Guid QuestionId { get; set; }
    public string AnswerValue { get; set; } = string.Empty;
    public CourseEvaluationResponse Response { get; set; } = null!;
    public CourseEvaluationQuestion Question { get; set; } = null!;
}

public sealed class CourseSuggestion
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid? StudentUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public FeedbackSuggestionStatus Status { get; set; } = FeedbackSuggestionStatus.Submitted;
    public string? InternalNote { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course Course { get; set; } = null!;
    public ApplicationUser? Student { get; set; }
    public FeedbackCategory? Category { get; set; }
}

public sealed class CourseImprovementAction
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid? RelatedFeedbackId { get; set; }
    public Guid? CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ImprovementPriority Priority { get; set; } = ImprovementPriority.Normal;
    public ImprovementStatus Status { get; set; } = ImprovementStatus.Proposed;
    public Guid? AssignedToUserId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset? DueAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? ResolutionReason { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course Course { get; set; } = null!;
    public FeedbackCategory? Category { get; set; }
    public ApplicationUser? AssignedTo { get; set; }
    public ApplicationUser CreatedBy { get; set; } = null!;
}

public sealed class FeedbackAttentionRecord
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string FeedbackType { get; set; } = "Review";
    public Guid FeedbackReferenceId { get; set; }
    public FeedbackAttentionPriority Priority { get; set; } = FeedbackAttentionPriority.Normal;
    public FeedbackAttentionStatus Status { get; set; } = FeedbackAttentionStatus.Open;
    public Guid? AssignedToUserId { get; set; }
    public string? EscalationReason { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EscalatedAtUtc { get; set; }
    public DateTimeOffset? ResolvedAtUtc { get; set; }
    public Course Course { get; set; } = null!;
    public ApplicationUser? AssignedTo { get; set; }
}

public sealed class FeedbackSettings
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public bool ReviewsEnabled { get; set; } = true;
    public bool WrittenFeedbackEnabled { get; set; } = true;
    public bool InstructorResponsesEnabled { get; set; } = true;
    public bool SurveysEnabled { get; set; } = true;
    public int EditingPeriodDays { get; set; } = 30;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course Course { get; set; } = null!;
}

public sealed class FeedbackAuditLog
{
    public Guid Id { get; set; }
    public Guid ActorUserId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? PreviousState { get; set; }
    public string? NewState { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser Actor { get; set; } = null!;
}
