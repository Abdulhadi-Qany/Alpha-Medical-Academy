namespace AlphaMedicalAcademy.Server.Data;

public sealed class AssessmentQuestion
{
    public Guid Id { get; set; }

    public Guid AssessmentId { get; set; }

    public string Prompt { get; set; } = string.Empty;

    public int Position { get; set; }

    public LessonAssessment Assessment { get; set; } = null!;

    public ICollection<AssessmentOption> Options { get; set; } = new List<AssessmentOption>();
}
