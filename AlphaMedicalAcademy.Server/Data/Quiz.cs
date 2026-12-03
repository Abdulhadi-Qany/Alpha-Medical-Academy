namespace AlphaMedicalAcademy.Server.Data;

public enum QuestionType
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

public enum QuestionDifficulty
{
    Easy,
    Medium,
    Hard
}

public enum GradingMode
{
    Automatic,
    Manual,
    Hybrid
}

public sealed class Quiz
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

    public int? TimeLimitMinutes { get; set; }

    public bool RandomizeQuestions { get; set; }

    public bool RandomizeAnswers { get; set; }

    public DateTimeOffset? AvailableFromUtc { get; set; }

    public DateTimeOffset? AvailableUntilUtc { get; set; }

    public ResultVisibility ResultVisibility { get; set; } = ResultVisibility.AfterSubmission;

    public GradingMode GradingMode { get; set; } = GradingMode.Automatic;

    public bool AllowPartialMarks { get; set; }

    public bool AllowNegativeMarking { get; set; }

    public decimal NegativeMarkPenaltyPercent { get; set; } = 0;

    public bool RequireAllQuestions { get; set; } = true;

    public bool ShowCorrectAnswers { get; set; } = true;

    public bool ShowExplanations { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public Course Course { get; set; } = null!;

    public CourseSection? Section { get; set; }

    public CourseLesson? Lesson { get; set; }

    public ApplicationUser CreatedBy { get; set; } = null!;

    public ICollection<QuizQuestion> QuizQuestions { get; set; } = new List<QuizQuestion>();

    public ICollection<QuizAttempt> Attempts { get; set; } = new List<QuizAttempt>();
}

public enum ResultVisibility
{
    Hidden,
    AfterSubmission,
    AfterDeadline,
    AfterGrading
}