namespace AlphaMedicalAcademy.Server.Data;

public sealed class AssessmentOption
{
    public Guid Id { get; set; }

    public Guid QuestionId { get; set; }

    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public int Position { get; set; }

    public AssessmentQuestion Question { get; set; } = null!;
}
