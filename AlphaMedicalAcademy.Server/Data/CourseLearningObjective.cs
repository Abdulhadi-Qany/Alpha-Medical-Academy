namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseLearningObjective
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public int Position { get; set; }

    public string Description { get; set; } = string.Empty;

    public Course Course { get; set; } = null!;
}
