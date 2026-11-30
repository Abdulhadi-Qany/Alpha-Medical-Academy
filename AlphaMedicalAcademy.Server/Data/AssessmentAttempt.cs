namespace AlphaMedicalAcademy.Server.Data;

public sealed class AssessmentAttempt
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid AssessmentId { get; set; }

    public int ScorePercent { get; set; }

    public bool Passed { get; set; }

    public DateTimeOffset SubmittedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public LessonAssessment Assessment { get; set; } = null!;

    public ICollection<AssessmentAnswer> Answers { get; set; } = new List<AssessmentAnswer>();
}
