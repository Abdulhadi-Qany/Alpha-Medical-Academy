using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AlphaMedicalAcademy.Server.Auth;

/// <summary>
/// Seeds the default achievement catalog.
/// </summary>
public static class AchievementSeeder
{
    public static async Task SeedAsync(ApplicationDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Achievements.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Achievements already seeded, skipping.");
            return;
        }

        var achievements = new List<Achievement>
        {
            // Enrollment milestones
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIRST_ENROLLMENT",
                Title = "First Steps",
                Description = "Enrolled in your first course.",
                IconUrl = "/icons/achievements/first-enrollment.svg",
                Category = AchievementCategory.Enrollment,
                Trigger = AchievementTrigger.FirstEnrollment,
                TriggerThreshold = 1,
                XpReward = 50,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TEN_ENROLLMENTS",
                Title = "Knowledge Seeker",
                Description = "Enrolled in 10 courses.",
                IconUrl = "/icons/achievements/ten-enrollments.svg",
                Category = AchievementCategory.Enrollment,
                Trigger = AchievementTrigger.CourseCompletions, // using same trigger as completions for simplicity
                TriggerThreshold = 10,
                XpReward = 200,
                IsActive = true
            },

            // Completion milestones
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIRST_COMPLETION",
                Title = "Finisher",
                Description = "Completed your first course.",
                IconUrl = "/icons/achievements/first-completion.svg",
                Category = AchievementCategory.Completion,
                Trigger = AchievementTrigger.FirstCompletion,
                TriggerThreshold = 1,
                XpReward = 100,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIVE_COMPLETIONS",
                Title = "Scholar",
                Description = "Completed 5 courses.",
                IconUrl = "/icons/achievements/five-completions.svg",
                Category = AchievementCategory.Completion,
                Trigger = AchievementTrigger.CourseCompletions,
                TriggerThreshold = 5,
                XpReward = 300,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TEN_COMPLETIONS",
                Title = "Master Learner",
                Description = "Completed 10 courses.",
                IconUrl = "/icons/achievements/ten-completions.svg",
                Category = AchievementCategory.Completion,
                Trigger = AchievementTrigger.CourseCompletions,
                TriggerThreshold = 10,
                XpReward = 500,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TWENTY_FIVE_COMPLETIONS",
                Title = "Lifelong Learner",
                Description = "Completed 25 courses.",
                IconUrl = "/icons/achievements/twentyfive-completions.svg",
                Category = AchievementCategory.Completion,
                Trigger = AchievementTrigger.CourseCompletions,
                TriggerThreshold = 25,
                XpReward = 1000,
                IsActive = true
            },

            // Assessment milestones
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIRST_ASSESSMENT",
                Title = "Test Taker",
                Description = "Passed your first assessment.",
                IconUrl = "/icons/achievements/first-assessment.svg",
                Category = AchievementCategory.Assessment,
                Trigger = AchievementTrigger.AssessmentPassed,
                TriggerThreshold = 1,
                XpReward = 25,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TEN_ASSESSMENTS",
                Title = "Quiz Master",
                Description = "Passed 10 assessments.",
                IconUrl = "/icons/achievements/ten-assessments.svg",
                Category = AchievementCategory.Assessment,
                Trigger = AchievementTrigger.AssessmentsPassed,
                TriggerThreshold = 10,
                XpReward = 200,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "PERFECT_SCORE",
                Title = "Perfectionist",
                Description = "Achieved a perfect score on an assessment.",
                IconUrl = "/icons/achievements/perfect-score.svg",
                Category = AchievementCategory.Assessment,
                Trigger = AchievementTrigger.PerfectScore,
                TriggerThreshold = 1,
                XpReward = 150,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIFTY_ASSESSMENTS",
                Title = "Assessment Champion",
                Description = "Passed 50 assessments.",
                IconUrl = "/icons/achievements/fifty-assessments.svg",
                Category = AchievementCategory.Assessment,
                Trigger = AchievementTrigger.AssessmentsPassed,
                TriggerThreshold = 50,
                XpReward = 750,
                IsActive = true
            },

            // Streak milestones
            new()
            {
                Id = Guid.NewGuid(),
                Code = "THREE_DAY_STREAK",
                Title = "Consistent Learner",
                Description = "Learned for 3 consecutive days.",
                IconUrl = "/icons/achievements/streak-3.svg",
                Category = AchievementCategory.Streak,
                Trigger = AchievementTrigger.LoginStreak,
                TriggerThreshold = 3,
                XpReward = 50,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "SEVEN_DAY_STREAK",
                Title = "Weekly Warrior",
                Description = "Learned for 7 consecutive days.",
                IconUrl = "/icons/achievements/streak-7.svg",
                Category = AchievementCategory.Streak,
                Trigger = AchievementTrigger.LoginStreak,
                TriggerThreshold = 7,
                XpReward = 150,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "THIRTY_DAY_STREAK",
                Title = "Monthly Master",
                Description = "Learned for 30 consecutive days.",
                IconUrl = "/icons/achievements/streak-30.svg",
                Category = AchievementCategory.Streak,
                Trigger = AchievementTrigger.LoginStreak,
                TriggerThreshold = 30,
                XpReward = 500,
                IsActive = true
            },

            // Study time milestones
            new()
            {
                Id = Guid.NewGuid(),
                Code = "ONE_HOUR_STUDY",
                Title = "Getting Started",
                Description = "Accumulated 1 hour of study time.",
                IconUrl = "/icons/achievements/1h-study.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.TotalStudyTime,
                TriggerThreshold = 60, // minutes
                XpReward = 25,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TEN_HOUR_STUDY",
                Title = "Dedicated Student",
                Description = "Accumulated 10 hours of study time.",
                IconUrl = "/icons/achievements/10h-study.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.TotalStudyTime,
                TriggerThreshold = 600, // minutes
                XpReward = 200,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIFTY_HOUR_STUDY",
                Title = "Study Marathoner",
                Description = "Accumulated 50 hours of study time.",
                IconUrl = "/icons/achievements/50h-study.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.TotalStudyTime,
                TriggerThreshold = 3000, // minutes
                XpReward = 500,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "ONE_HUNDRED_HOUR_STUDY",
                Title = "Century Scholar",
                Description = "Accumulated 100 hours of study time.",
                IconUrl = "/icons/achievements/100h-study.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.TotalStudyTime,
                TriggerThreshold = 6000, // minutes
                XpReward = 1000,
                IsActive = true
            },

            // Lesson milestones
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIRST_LESSON",
                Title = "First Lesson",
                Description = "Completed your first lesson.",
                IconUrl = "/icons/achievements/first-lesson.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.LessonsCompleted,
                TriggerThreshold = 1,
                XpReward = 10,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TEN_LESSONS",
                Title = "Lesson Taker",
                Description = "Completed 10 lessons.",
                IconUrl = "/icons/achievements/ten-lessons.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.LessonsCompleted,
                TriggerThreshold = 10,
                XpReward = 50,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "FIFTY_LESSONS",
                Title = "Lesson Master",
                Description = "Completed 50 lessons.",
                IconUrl = "/icons/achievements/fifty-lessons.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.LessonsCompleted,
                TriggerThreshold = 50,
                XpReward = 200,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "HUNDRED_LESSONS",
                Title = "Lesson Legend",
                Description = "Completed 100 lessons.",
                IconUrl = "/icons/achievements/hundred-lessons.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.LessonsCompleted,
                TriggerThreshold = 100,
                XpReward = 500,
                IsActive = true
            },

            // Notes and Bookmarks
            new()
            {
                Id = Guid.NewGuid(),
                Code = "NOTE_TAKER",
                Title = "Note Taker",
                Description = "Created your first lesson note.",
                IconUrl = "/icons/achievements/note-taker.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.NotesCreated,
                TriggerThreshold = 1,
                XpReward = 15,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TEN_NOTES",
                Title = "Diligent Note Taker",
                Description = "Created 10 lesson notes.",
                IconUrl = "/icons/achievements/ten-notes.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.NotesCreated,
                TriggerThreshold = 10,
                XpReward = 100,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "BOOKMARKER",
                Title = "Bookmarker",
                Description = "Created your first bookmark.",
                IconUrl = "/icons/achievements/bookmarker.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.BookmarksCreated,
                TriggerThreshold = 1,
                XpReward = 15,
                IsActive = true
            },
            new()
            {
                Id = Guid.NewGuid(),
                Code = "TEN_BOOKMARKS",
                Title = "Organized Learner",
                Description = "Created 10 bookmarks.",
                IconUrl = "/icons/achievements/ten-bookmarks.svg",
                Category = AchievementCategory.Milestone,
                Trigger = AchievementTrigger.BookmarksCreated,
                TriggerThreshold = 10,
                XpReward = 75,
                IsActive = true
            }
        };

        await dbContext.Achievements.AddRangeAsync(achievements);
        await dbContext.SaveChangesAsync();
        // Logger would be passed in real usage; keeping simple here.
    }
}