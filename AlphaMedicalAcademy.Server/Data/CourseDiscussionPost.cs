namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseDiscussionPost
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid AuthorUserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool IsPinned { get; set; }

    public bool IsLocked { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public ApplicationUser Author { get; set; } = null!;

    public ICollection<CourseDiscussionReply> Replies { get; set; } = new List<CourseDiscussionReply>();
}
