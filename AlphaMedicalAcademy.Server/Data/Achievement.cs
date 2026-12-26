namespace AlphaMedicalAcademy.Server.Data;

public sealed class Achievement
{
    public Guid Id { get; set; }

    public string Code { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string IconUrl { get; set; } = null!;

    public AchievementCategory Category { get; set; }

    public AchievementTrigger Trigger { get; set; }

    public int TriggerThreshold { get; set; }

    public string? TriggerMetadata { get; set; }

    public int XpReward { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<StudentAchievement> StudentAchievements { get; set; } = new List<StudentAchievement>();
}

public enum AchievementCategory
{
    Enrollment,
    Completion,
    Assessment,
    Streak,
    Milestone,
    Social
}

public enum AchievementTrigger
{
    FirstEnrollment,
    FirstCompletion,
    CourseCompletions,
    AssessmentPassed,
    AssessmentsPassed,
    PerfectScore,
    LoginStreak,
    TotalStudyTime,
    LessonsCompleted,
    NotesCreated,
    BookmarksCreated
}

public sealed class StudentAchievement
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid AchievementId { get; set; }

    public DateTimeOffset EarnedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid? CourseId { get; set; }

    public string? AwardReason { get; set; }

    public Guid? AwardedByUserId { get; set; }

    public bool IsRevoked { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public string? RevocationReason { get; set; }

    public ApplicationUser Student { get; set; } = null!;

    public Achievement Achievement { get; set; } = null!;
}