namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseDiscussionReply
{
    public Guid Id { get; set; }

    public Guid PostId { get; set; }

    public Guid AuthorUserId { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseDiscussionPost Post { get; set; } = null!;

    public ApplicationUser Author { get; set; } = null!;
}
