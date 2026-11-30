namespace AlphaMedicalAcademy.Server.Data;

public sealed class QuizQuestion
{
    public Guid Id { get; set; }

    public Guid QuizId { get; set; }

    public Guid QuestionBankQuestionId { get; set; }

    public int Position { get; set; }

    public decimal Marks { get; set; } = 1;

    public decimal? NegativeMarks { get; set; }

    public Quiz Quiz { get; set; } = null!;

    public QuestionBankQuestion QuestionBankQuestion { get; set; } = null!;
}