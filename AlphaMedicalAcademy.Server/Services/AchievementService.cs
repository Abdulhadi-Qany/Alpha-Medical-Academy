using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

/// <summary>
/// Evaluates and awards achievements based on verifiable student activity.
/// </summary>
public interface IAchievementService
{
    Task EvaluateAndAwardAsync(Guid studentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Achievement>> GetAvailableAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<StudentAchievement>> GetEarnedAsync(Guid studentId, CancellationToken cancellationToken = default);
}

public sealed class AchievementService(ApplicationDbContext dbContext) : IAchievementService
{
    private static readonly IReadOnlyDictionary<AchievementTrigger, Func<Achievement, Guid, ApplicationDbContext, CancellationToken, Task<int>>> Evaluators = new Dictionary<AchievementTrigger, Func<Achievement, Guid, ApplicationDbContext, CancellationToken, Task<int>>>
    {
        [AchievementTrigger.FirstEnrollment] = async (achievement, studentId, ctx, ct) =>
            await ctx.Enrollments.CountAsync(e => e.StudentUserId == studentId, ct),

        [AchievementTrigger.FirstCompletion] = async (achievement, studentId, ctx, ct) =>
            await ctx.Enrollments.CountAsync(e => e.StudentUserId == studentId && e.Status == EnrollmentStatus.Completed, ct),

        [AchievementTrigger.CourseCompletions] = async (achievement, studentId, ctx, ct) =>
            await ctx.Enrollments.CountAsync(e => e.StudentUserId == studentId && e.Status == EnrollmentStatus.Completed, ct),

        [AchievementTrigger.AssessmentPassed] = async (achievement, studentId, ctx, ct) =>
            await ctx.AssessmentAttempts.CountAsync(a => a.StudentUserId == studentId && a.Passed, ct),

        [AchievementTrigger.AssessmentsPassed] = async (achievement, studentId, ctx, ct) =>
            await ctx.AssessmentAttempts.CountAsync(a => a.StudentUserId == studentId && a.Passed, ct),

        [AchievementTrigger.PerfectScore] = async (achievement, studentId, ctx, ct) =>
            await ctx.AssessmentAttempts.CountAsync(a => a.StudentUserId == studentId && a.ScorePercent == 100, ct),

        [AchievementTrigger.LoginStreak] = async (achievement, studentId, ctx, ct) =>
        {
            var days = await ctx.InAppNotifications
                .Where(n => n.RecipientUserId == studentId)
                .OrderByDescending(n => n.CreatedAtUtc)
                .Select(n => n.CreatedAtUtc.Date)
                .Distinct()
                .Take(achievement.TriggerThreshold)
                .ToListAsync(ct);
            return days.Count;
        },

        [AchievementTrigger.TotalStudyTime] = async (achievement, studentId, ctx, ct) =>
            (int)await ctx.LessonProgress
                .Where(p => p.StudentUserId == studentId)
                .SumAsync(p => (long)p.TotalWatchTimeSeconds, ct) / 60, // minutes

        [AchievementTrigger.LessonsCompleted] = async (achievement, studentId, ctx, ct) =>
            await ctx.LessonProgress.CountAsync(p => p.StudentUserId == studentId, ct),

        [AchievementTrigger.NotesCreated] = async (achievement, studentId, ctx, ct) =>
            await ctx.LessonNotes.CountAsync(n => n.StudentUserId == studentId, ct),

        [AchievementTrigger.BookmarksCreated] = async (achievement, studentId, ctx, ct) =>
            await ctx.LessonBookmarks.CountAsync(b => b.StudentUserId == studentId, ct),
    };

    public async Task EvaluateAndAwardAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var achievements = await dbContext.Achievements
            .Where(a => a.IsActive)
            .ToListAsync(cancellationToken);

        var earnedIds = await dbContext.StudentAchievements
            .Where(sa => sa.StudentUserId == studentId)
            .Select(sa => sa.AchievementId)
            .ToHashSetAsync(cancellationToken);

        foreach (var achievement in achievements)
        {
            if (earnedIds.Contains(achievement.Id)) continue;

            if (!Evaluators.TryGetValue(achievement.Trigger, out var evaluator)) continue;

            var progress = await evaluator(achievement, studentId, dbContext, cancellationToken);
            if (progress >= achievement.TriggerThreshold)
            {
                dbContext.StudentAchievements.Add(new StudentAchievement
                {
                    Id = Guid.NewGuid(),
                    StudentUserId = studentId,
                    AchievementId = achievement.Id,
                    EarnedAtUtc = DateTimeOffset.UtcNow
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Achievement>> GetAvailableAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Achievements.Where(a => a.IsActive).ToListAsync(cancellationToken);

    public async Task<IReadOnlyCollection<StudentAchievement>> GetEarnedAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await dbContext.StudentAchievements
            .Where(sa => sa.StudentUserId == studentId)
            .Include(sa => sa.Achievement)
            .OrderByDescending(sa => sa.EarnedAtUtc)
            .ToListAsync(cancellationToken);
}