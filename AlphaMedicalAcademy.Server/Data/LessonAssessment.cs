namespace AlphaMedicalAcademy.Server.Data;

public sealed class LessonAssessment
{
    public Guid Id { get; set; }

    public Guid LessonId { get; set; }

    public string Title { get; set; } = string.Empty;

    public int PassingScorePercent { get; set; } = 70;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseLesson Lesson { get; set; } = null!;

    public ICollection<AssessmentQuestion> Questions { get; set; } = new List<AssessmentQuestion>();

    public ICollection<AssessmentAttempt> Attempts { get; set; } = new List<AssessmentAttempt>();
}
