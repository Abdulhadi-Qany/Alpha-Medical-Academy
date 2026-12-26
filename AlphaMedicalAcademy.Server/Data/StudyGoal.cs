namespace AlphaMedicalAcademy.Server.Data;

public sealed class StudyGoal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int TargetMinutesPerWeek { get; set; } = 120;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;
}