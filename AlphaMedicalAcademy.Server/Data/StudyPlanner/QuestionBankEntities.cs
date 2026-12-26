using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaMedicalAcademy.Server.Data.StudyPlanner;

public enum QuestionDifficulty
{
    Easy = 0,
    Medium = 1,
    Hard = 2,
    Expert = 3
}

public enum SpacedRepetitionAlgorithm
{
    SM2 = 0,
    Leitner = 1,
    FSRS = 2
}

public sealed class QuestionBankItem
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid? CourseId { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Question { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string? Answer { get; set; }

    [MaxLength(1000)]
    public string? Explanation { get; set; }

    public QuestionDifficulty Difficulty { get; set; } = QuestionDifficulty.Medium;

    [MaxLength(200)]
    public string? Tags { get; set; }

    [MaxLength(200)]
    public string? Source { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;

    [ForeignKey(nameof(CourseId))]
    public Course? Course { get; set; }

    public ICollection<QuestionReview> Reviews { get; set; } = new List<QuestionReview>();
}

public sealed class QuestionReview
{
    public Guid Id { get; set; }

    public Guid QuestionBankItemId { get; set; }

    public int Quality { get; set; } // 0-5 for SM2

    public int IntervalDays { get; set; }

    public double EaseFactor { get; set; }

    public DateTimeOffset ReviewedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset NextReviewAtUtc { get; set; }

    public int RepetitionCount { get; set; }

    public int Lapses { get; set; }

    // Navigation properties
    [ForeignKey(nameof(QuestionBankItemId))]
    public QuestionBankItem QuestionBankItem { get; set; } = null!;
}

public sealed class SpacedRepetitionSettings
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public SpacedRepetitionAlgorithm Algorithm { get; set; } = SpacedRepetitionAlgorithm.SM2;

    public double InitialEaseFactor { get; set; } = 2.5;

    public int MinIntervalDays { get; set; } = 1;

    public int MaxIntervalDays { get; set; } = 365;

    public double EasyBonus { get; set; } = 1.3;

    public double HardPenalty { get; set; } = 1.2;

    public int NewCardsPerDay { get; set; } = 20;

    public int MaxReviewsPerDay { get; set; } = 100;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;
}