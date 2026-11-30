namespace AlphaMedicalAcademy.Server.Data;

public sealed class EnrollmentStatusHistory
{
    public Guid Id { get; set; }

    public Guid EnrollmentId { get; set; }

    public EnrollmentStatus? FromStatus { get; set; }

    public EnrollmentStatus ToStatus { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public DateTimeOffset ChangedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public string? Note { get; set; }

    public Enrollment Enrollment { get; set; } = null!;
}