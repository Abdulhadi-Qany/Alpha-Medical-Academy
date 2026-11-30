namespace AlphaMedicalAcademy.Server.Data;

public sealed class QuestionCategory
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? IconUrl { get; set; }

    public int Position { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<QuestionTopic> Topics { get; set; } = new List<QuestionTopic>();

    public ICollection<QuestionBankQuestion> Questions { get; set; } = new List<QuestionBankQuestion>();
}

public sealed class QuestionTopic
{
    public Guid Id { get; set; }

    public Guid CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int Position { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public QuestionCategory Category { get; set; } = null!;

    public ICollection<QuestionBankQuestion> Questions { get; set; } = new List<QuestionBankQuestion>();
}

public sealed class QuestionTag
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Color { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<QuestionBankQuestionTag> QuestionTags { get; set; } = new List<QuestionBankQuestionTag>();
}

public sealed class QuestionBankQuestionTag
{
    public Guid QuestionId { get; set; }

    public Guid TagId { get; set; }

    public QuestionBankQuestion Question { get; set; } = null!;

    public QuestionTag Tag { get; set; } = null!;
}

public enum DifficultyLevel
{
    Beginner,
    Intermediate,
    Advanced,
    Expert
}

public sealed class QuestionBankQuestion
{
    public Guid Id { get; set; }

    public Guid? CategoryId { get; set; }

    public Guid? TopicId { get; set; }

    public QuestionType Type { get; set; }

    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;

    public string Prompt { get; set; } = string.Empty;

    public string? Explanation { get; set; }

    public string? Reference { get; set; }

    public string? ImageUrl { get; set; }

    public decimal Marks { get; set; } = 1;

    public decimal? NegativeMarks { get; set; }

    public int EstimatedTimeSeconds { get; set; } = 60;

    public int Version { get; set; } = 1;

    public Guid? PreviousVersionId { get; set; }

    public QuestionBankQuestion? PreviousVersion { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsApproved { get; set; } = false;

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public QuestionCategory? Category { get; set; }

    public QuestionTopic? Topic { get; set; }

    public ApplicationUser CreatedBy { get; set; } = null!;

    public ICollection<QuestionBankOption> Options { get; set; } = new List<QuestionBankOption>();

    public ICollection<QuestionBankQuestionTag> Tags { get; set; } = new List<QuestionBankQuestionTag>();

    public ICollection<QuizQuestion> QuizQuestions { get; set; } = new List<QuizQuestion>();

    public ICollection<QuestionBankQuestionVersion> Versions { get; set; } = new List<QuestionBankQuestionVersion>();
}

public sealed class QuestionBankQuestionVersion
{
    public Guid Id { get; set; }

    public Guid QuestionId { get; set; }

    public int Version { get; set; }

    public QuestionType Type { get; set; }

    public string Prompt { get; set; } = string.Empty;

    public string? Explanation { get; set; }

    public string? Reference { get; set; }

    public string? ImageUrl { get; set; }

    public decimal Marks { get; set; }

    public decimal? NegativeMarks { get; set; }

    public int EstimatedTimeSeconds { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public QuestionBankQuestion Question { get; set; } = null!;

    public ApplicationUser CreatedBy { get; set; } = null!;

    public ICollection<QuestionBankOption> Options { get; set; } = new List<QuestionBankOption>();
}

public sealed class QuestionBankOption
{
    public Guid Id { get; set; }

    public Guid QuestionId { get; set; }

    public int Position { get; set; }

    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public string? Explanation { get; set; }

    public string? ImageUrl { get; set; }

    public QuestionBankQuestion Question { get; set; } = null!;

    // For matching questions
    public string? MatchText { get; set; }

    // For ordering questions
    public int? OrderIndex { get; set; }
}