using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaMedicalAcademy.Server.Data.StudyPlanner;

public enum StudyGroupStatus
{
    Open = 0,
    Closed = 1,
    Archived = 2
}

public enum StudyGroupRole
{
    Member = 0,
    Moderator = 1,
    Owner = 2
}

public sealed class StudyGroup
{
    public Guid Id { get; set; }

    public Guid OwnerUserId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Subject { get; set; } = string.Empty;

    [MaxLength(100)]
    public string CourseId { get; set; } = string.Empty;

    public StudyGroupStatus Status { get; set; } = StudyGroupStatus.Open;

    public int MaxMembers { get; set; } = 10;

    public bool IsPrivate { get; set; } = false;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(OwnerUserId))]
    public ApplicationUser Owner { get; set; } = null!;

    public ICollection<StudyGroupMember> Members { get; set; } = new List<StudyGroupMember>();
    public ICollection<StudyGroupPost> Posts { get; set; } = new List<StudyGroupPost>();
    public ICollection<StudyGroupEvent> Events { get; set; } = new List<StudyGroupEvent>();
}

public sealed class StudyGroupMember
{
    public Guid Id { get; set; }

    public Guid StudyGroupId { get; set; }

    public Guid UserId { get; set; }

    public StudyGroupRole Role { get; set; } = StudyGroupRole.Member;

    public DateTimeOffset JoinedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudyGroupId))]
    public StudyGroup StudyGroup { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser User { get; set; } = null!;
}

public sealed class StudyGroupPost
{
    public Guid Id { get; set; }

    public Guid StudyGroupId { get; set; }

    public Guid AuthorUserId { get; set; }

    [Required]
    [MaxLength(5000)]
    public string Content { get; set; } = string.Empty;

    public Guid? ParentPostId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    // Navigation properties
    [ForeignKey(nameof(StudyGroupId))]
    public StudyGroup StudyGroup { get; set; } = null!;

    [ForeignKey(nameof(AuthorUserId))]
    public ApplicationUser Author { get; set; } = null!;

    [ForeignKey(nameof(ParentPostId))]
    public StudyGroupPost? ParentPost { get; set; }

    public ICollection<StudyGroupPost> Replies { get; set; } = new List<StudyGroupPost>();
}

public sealed class StudyGroupEvent
{
    public Guid Id { get; set; }

    public Guid StudyGroupId { get; set; }

    public Guid CreatorUserId { get; set; }

    [Required]
    [MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public DateTimeOffset StartsAtUtc { get; set; }

    public DateTimeOffset EndsAtUtc { get; set; }

    [MaxLength(500)]
    public string Location { get; set; } = string.Empty;

    public bool IsVirtual { get; set; } = false;

    [MaxLength(500)]
    public string MeetingUrl { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudyGroupId))]
    public StudyGroup StudyGroup { get; set; } = null!;

    [ForeignKey(nameof(CreatorUserId))]
    public ApplicationUser Creator { get; set; } = null!;

    public ICollection<StudyGroupEventAttendee> Attendees { get; set; } = new List<StudyGroupEventAttendee>();
}

public sealed class StudyGroupEventAttendee
{
    public Guid Id { get; set; }

    public Guid StudyGroupEventId { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset RespondedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public bool IsAttending { get; set; } = true;

    // Navigation properties
    [ForeignKey(nameof(StudyGroupEventId))]
    public StudyGroupEvent StudyGroupEvent { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser User { get; set; } = null!;
}