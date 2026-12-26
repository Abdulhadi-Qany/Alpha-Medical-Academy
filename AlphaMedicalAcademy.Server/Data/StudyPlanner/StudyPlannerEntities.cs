using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaMedicalAcademy.Server.Data.StudyPlanner;

public enum StudySessionType
{
    Study = 0,
    Review = 1,
    Practice = 2,
    Assessment = 3,
    Break = 4
}

public enum StudySessionStatus
{
    Planned = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3,
    Rescheduled = 4
}

public sealed class StudySession
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid? CourseId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public DateTimeOffset StartAtUtc { get; set; }

    public DateTimeOffset EndAtUtc { get; set; }

    public int DurationMinutes { get; set; }

    public StudySessionType Type { get; set; } = StudySessionType.Study;

    public StudySessionStatus Status { get; set; } = StudySessionStatus.Planned;

    [MaxLength(5000)]
    public string? Notes { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;

    [ForeignKey(nameof(CourseId))]
    public Course? Course { get; set; }
}

public sealed class StudyPlan
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public DateTimeOffset StartDate { get; set; }

    public DateTimeOffset EndDate { get; set; }

    public int TargetMinutesPerWeek { get; set; } = 120;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;
}