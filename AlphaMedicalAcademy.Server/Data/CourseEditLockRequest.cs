namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseEditLockRequest
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid RequestedByUserId { get; set; }

    public string Status { get; set; } = "Pending";

    public string? Reason { get; set; }

    public DateTimeOffset RequestedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public string? ReviewComment { get; set; }

    public Course Course { get; set; } = null!;

    public ApplicationUser RequestedBy { get; set; } = null!;

    public ApplicationUser? ReviewedBy { get; set; }
}