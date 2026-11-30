namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseWishlistItem
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid CourseId { get; set; }

    public DateTimeOffset SavedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public Course Course { get; set; } = null!;
}
