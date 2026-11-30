namespace AlphaMedicalAcademy.Server.Data;

public enum QuizAttemptStatus
{
    InProgress,
    Submitted,
    Graded,
    Expired,
    Abandoned
}

public sealed class QuizAttempt
{
    public Guid Id { get; set; }

    public Guid QuizId { get; set; }

    public Guid StudentUserId { get; set; }

    public QuizAttemptStatus Status { get; set; } = QuizAttemptStatus.InProgress;

    public int AttemptNumber { get; set; } = 1;

    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;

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

    public Quiz Quiz { get; set; } = null!;

    public ApplicationUser Student { get; set; } = null!;

    public ApplicationUser? GradedBy { get; set; }

    public ICollection<QuizAnswer> Answers { get; set; } = new List<QuizAnswer>();
}

public sealed class QuizAnswer
{
    public Guid Id { get; set; }

    public Guid AttemptId { get; set; }

    public Guid QuizQuestionId { get; set; }

    public Guid QuestionBankQuestionId { get; set; }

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

    public QuizAttempt Attempt { get; set; } = null!;

    public QuizQuestion QuizQuestion { get; set; } = null!;

    public QuestionBankQuestion QuestionBankQuestion { get; set; } = null!;

    public ApplicationUser? GradedBy { get; set; }
}