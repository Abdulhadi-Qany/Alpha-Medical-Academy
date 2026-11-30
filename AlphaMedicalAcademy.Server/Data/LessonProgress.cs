namespace AlphaMedicalAcademy.Server.Data;

public sealed class LessonProgress
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid LessonId { get; set; }

    public Guid? VideoAssetId { get; set; }
    public double LastPositionSeconds { get; set; }
    public int? TotalDurationSeconds { get; set; }
    public double WatchedPercent { get; set; }
    public DateTimeOffset? LastPlaybackAtUtc { get; set; }

    // New analytics fields
    public int TotalWatchTimeSeconds { get; set; }
    public DateTimeOffset? LastAccessedAtUtc { get; set; }
    public int AccessCount { get; set; }

    public DateTimeOffset CompletedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public CourseLesson Lesson { get; set; } = null!;
}
