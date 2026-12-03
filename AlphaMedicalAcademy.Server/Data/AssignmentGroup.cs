namespace AlphaMedicalAcademy.Server.Data;

public enum AssignmentGroupMode
{
    Individual,
    Group
}

public sealed class AssignmentGroup
{
    public Guid Id { get; set; }

    public Guid AssignmentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int MaxMembers { get; set; } = 4;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseAssignment Assignment { get; set; } = null!;

    public ICollection<GroupMembership> Memberships { get; set; } = new List<GroupMembership>();

    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
}

public sealed class GroupMembership
{
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }

    public Guid StudentUserId { get; set; }

    public bool IsLeader { get; set; }

    public DateTimeOffset JoinedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public AssignmentGroup Group { get; set; } = null!;

    public ApplicationUser Student { get; set; } = null!;
}
