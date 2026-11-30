namespace AlphaMedicalAcademy.Server.Data;

public enum ExamStatus
{
    Draft,
    Scheduled,
    Active,
    Completed,
    Archived
}

public enum ExamAttemptStatus
{
    NotStarted,
    InProgress,
    Submitted,
    AutoSubmitted,
    Graded,
    Expired,
    Abandoned
}

public enum ExamResultVisibility
{
    Hidden,
    AfterSubmission,
    AfterDeadline,
    AfterGrading,
    AfterPublication
}

public sealed class Exam
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid? SectionId { get; set; }

    public Guid? LessonId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Instructions { get; set; } = string.Empty;

    public int PassingScorePercent { get; set; } = 70;

    public int MaximumAttempts { get; set; } = 1;

    public int TimeLimitMinutes { get; set; }

    public bool RandomizeQuestions { get; set; }

    public bool RandomizeAnswers { get; set; }

    public DateTimeOffset AvailableFromUtc { get; set; }

    public DateTimeOffset AvailableUntilUtc { get; set; }

    public ExamResultVisibility ResultVisibility { get; set; } = ExamResultVisibility.AfterGrading;

    public bool AllowPartialMarks { get; set; }

    public bool AllowNegativeMarking { get; set; }

    public decimal NegativeMarkPenaltyPercent { get; set; }

    public bool RequireAllQuestions { get; set; } = true;

    public bool ShowCorrectAnswers { get; set; } = true;

    public bool ShowExplanations { get; set; } = true;

    public bool EnableProctoring { get; set; }

    public string? ProctoringProvider { get; set; }

    public string? ProctoringConfigJson { get; set; }

    public bool RequireFullScreen { get; set; } = true;

    public bool PreventCopyPaste { get; set; } = true;

    public bool PreventRightClick { get; set; } = true;

    public int MaxTabSwitches { get; set; } = 3;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public ExamStatus Status { get; set; } = ExamStatus.Draft;

    public Course Course { get; set; } = null!;

    public CourseSection? Section { get; set; }

    public CourseLesson? Lesson { get; set; }

    public ApplicationUser CreatedBy { get; set; } = null!;

    public ICollection<ExamQuestion> ExamQuestions { get; set; } = new List<ExamQuestion>();

    public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
}

public sealed class ExamQuestion
{
    public Guid Id { get; set; }

    public Guid ExamId { get; set; }

    public Guid QuestionBankQuestionId { get; set; }

    public int Position { get; set; }

    public decimal Marks { get; set; } = 1;

    public decimal? NegativeMarks { get; set; }

    public Exam Exam { get; set; } = null!;

    public QuestionBankQuestion QuestionBankQuestion { get; set; } = null!;
}

public sealed class ExamAttempt
{
    public Guid Id { get; set; }

    public Guid ExamId { get; set; }

    public Guid StudentUserId { get; set; }

    public ExamAttemptStatus Status { get; set; } = ExamAttemptStatus.NotStarted;

    public int AttemptNumber { get; set; } = 1;

    public DateTimeOffset StartedAtUtc { get; set; }

    public DateTimeOffset? SubmittedAtUtc { get; set; }

    public DateTimeOffset? GradedAtUtc { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public int TimeSpentSeconds { get; set; }

    public int ScorePercent { get; set; }

    public bool Passed { get; set; }

    public decimal TotalMarksObtained { get; set; }

    public decimal TotalMarksAvailable { get; set; }

    public string? GradingNotes { get; set; }

    public Guid? GradedByUserId { get; set; }

    public Exam Exam { get; set; } = null!;

    public ApplicationUser Student { get; set; } = null!;

    public ApplicationUser? GradedBy { get; set; }

    public ICollection<ExamAnswer> Answers { get; set; } = new List<ExamAnswer>();

    public ICollection<ExamAuditEvent> AuditEvents { get; set; } = new List<ExamAuditEvent>();
}

public enum ExamAnswerType
{
    SingleChoice,
    MultipleSelect,
    TrueFalse,
    FillInTheBlank,
    ShortAnswer,
    Matching,
    Ordering,
    ImageBased,
    CaseBased
}

public sealed class ExamAnswer
{
    public Guid Id { get; set; }

    public Guid AttemptId { get; set; }

    public Guid ExamQuestionId { get; set; }

    public Guid QuestionBankQuestionId { get; set; }

    public ExamAnswerType Type { get; set; }

    // For single/multiple choice
    public ICollection<Guid> SelectedOptionIds { get; set; } = new List<Guid>();

    // For fill in the blank
    public string? TextAnswer { get; set; }

    // For short answer
    public string? TextResponse { get; set; }

    // For matching - JSON of pairs
    public string? MatchingPairsJson { get; set; }

    // For ordering - JSON of ordered IDs
    public string? OrderingJson { get; set; }

    // For case-based - JSON of responses
    public string? CaseResponseJson { get; set; }

    public bool IsMarkedForReview { get; set; }

    public bool IsAutoGraded { get; set; }

    public bool IsCorrect { get; set; }

    public decimal MarksObtained { get; set; }

    public decimal? NegativeMarksApplied { get; set; }

    public string? GradingNotes { get; set; }

    public DateTimeOffset? GradedAtUtc { get; set; }

    public Guid? GradedByUserId { get; set; }

    public ExamAttempt Attempt { get; set; } = null!;

    public ExamQuestion ExamQuestion { get; set; } = null!;

    public QuestionBankQuestion QuestionBankQuestion { get; set; } = null!;

    public ApplicationUser? GradedBy { get; set; }
}

public enum ExamAuditEventType
{
    AttemptStarted,
    QuestionViewed,
    AnswerSaved,
    AnswerChanged,
    QuestionMarkedForReview,
    QuestionUnmarkedForReview,
    TabSwitchDetected,
    FullScreenExited,
    CopyPasteAttempted,
    RightClickBlocked,
    ConnectionLost,
    ConnectionRestored,
    TimeWarning,
    TimeExpired,
    AttemptSubmitted,
    AttemptAutoSubmitted,
    AttemptGraded,
    SuspiciousActivity,
    ProctoringEvent,
    UnauthorizedAccessAttempt
}

public sealed class ExamAuditEvent
{
    public Guid Id { get; set; }

    public Guid AttemptId { get; set; }

    public ExamAuditEventType EventType { get; set; }

    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;

    public string? DetailsJson { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public ExamAttempt Attempt { get; set; } = null!;
}