namespace AlphaMedicalAcademy.Server.Data;

public sealed class AssessmentAnswer
{
    public Guid Id { get; set; }

    public Guid AttemptId { get; set; }

    public Guid QuestionId { get; set; }

    public Guid SelectedOptionId { get; set; }

    public bool IsCorrect { get; set; }

    public AssessmentAttempt Attempt { get; set; } = null!;

    public AssessmentQuestion Question { get; set; } = null!;

    public AssessmentOption SelectedOption { get; set; } = null!;
}
