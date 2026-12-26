using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/onboarding")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorOnboardingController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var application = await dbContext.InstructorApplications
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);

        // Auto-create application if not exists (for legacy instructors)
        if (application is null)
        {
            var user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            application = new InstructorApplication
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                FirstName = user?.FirstName ?? profile.Name.Split(' ').FirstOrDefault() ?? "Instructor",
                LastName = user?.LastName ?? profile.Name.Split(' ').LastOrDefault() ?? "User",
                Email = user?.Email ?? "instructor@example.com",
                PhoneNumber = string.Empty,
                CredentialsSummary = "Legacy instructor profile",
                Status = InstructorApplicationStatus.Approved,
                ApplicationReference = $"LEGACY-{DateTimeOffset.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8]}",
                SubmittedAtUtc = DateTimeOffset.UtcNow,
                ReviewedAtUtc = DateTimeOffset.UtcNow,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.InstructorApplications.Add(application);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var onboarding = await dbContext.InstructorOnboardings
            .FirstOrDefaultAsync(o => o.InstructorProfileId == profile.Id, cancellationToken);
        
        if (onboarding is null)
        {
            // Auto-create onboarding with default tasks
            onboarding = CreateOnboarding(application.Id, profile.Id);
            dbContext.InstructorOnboardings.Add(onboarding);
            
            // Explicitly add tasks to context to ensure they're tracked
            foreach (var task in onboarding.Tasks)
            {
                dbContext.InstructorOnboardingTasks.Add(task);
            }
            
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Load tasks for existing onboarding
            await dbContext.Entry(onboarding).Collection(o => o.Tasks).LoadAsync(cancellationToken);
        }

        var tasks = onboarding.Tasks.OrderBy(task => task.SortOrder).ToList();
        var completed = tasks.Count(task => task.IsCompleted);
        return Ok(new
        {
            onboarding.Id,
            onboarding.IsCompleted,
            onboarding.CompletedAtUtc,
            CompletionPercentage = tasks.Count == 0 ? 100 : (int)Math.Round(completed * 100d / tasks.Count),
            NextRecommendedTask = tasks.FirstOrDefault(task => !task.IsCompleted),
            Tasks = tasks.Select(task => new
            {
                task.Id,
                task.TaskKey,
                task.Title,
                task.Description,
                task.IsRequired,
                task.IsCompleted,
                task.CompletedAtUtc,
                task.SortOrder
            })
        });
    }

    [HttpPut("tasks/{taskId:guid}")]
    public async Task<IActionResult> UpdateTask(Guid taskId, [FromBody] InstructorOnboardingTaskUpdate input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var task = await dbContext.InstructorOnboardingTasks
            .Include(t => t.Onboarding)
            .FirstOrDefaultAsync(t => t.Id == taskId &&
                t.Onboarding.InstructorProfileId == profile.Id, cancellationToken);
        if (task is null) return NotFound();

        task.IsCompleted = input.IsCompleted;
        task.CompletedAtUtc = input.IsCompleted ? DateTimeOffset.UtcNow : null;
        await dbContext.SaveChangesAsync(cancellationToken);

        var remaining = await dbContext.InstructorOnboardingTasks
            .Where(t => t.OnboardingId == task.OnboardingId)
            .ToListAsync(cancellationToken);
        var onboarding = await dbContext.InstructorOnboardings
            .FirstAsync(o => o.Id == task.OnboardingId, cancellationToken);
        onboarding.IsCompleted = remaining.All(t => t.IsCompleted || !t.IsRequired);
        onboarding.CompletedAtUtc = onboarding.IsCompleted ? DateTimeOffset.UtcNow : null;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            task.Id,
            TaskCompleted = task.IsCompleted,
            TaskCompletedAtUtc = task.CompletedAtUtc,
            OnboardingCompleted = onboarding.IsCompleted,
            OnboardingCompletedAtUtc = onboarding.CompletedAtUtc
        });
    }

    private static InstructorOnboarding CreateOnboarding(Guid applicationId, Guid instructorProfileId)
    {
        var onboarding = new InstructorOnboarding
        {
            Id = Guid.NewGuid(),
            ApplicationId = applicationId,
            InstructorProfileId = instructorProfileId,
            IsCompleted = false,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        (string Key, string Title, string Description, bool Required, int Order)[] tasks =
        [
            ("confirm-profile", "Confirm professional profile", "Review your approved name, title and department.", true, 1),
            ("complete-photo", "Add profile image", "Upload or confirm a professional profile image.", false, 2),
            ("complete-bio", "Complete biography", "Describe your clinical and academic background.", true, 3),
            ("confirm-expertise", "Confirm expertise", "Review and confirm your teaching specialties.", true, 4),
            ("teaching-language", "Configure teaching language", "Select the languages you can teach in.", false, 5),
            ("instructor-policies", "Review instructor policies", "Read and accept the instructor operating policies.", true, 6),
            ("publishing-guidelines", "Review publishing guidelines", "Understand course quality and publication requirements.", true, 7),
            ("orientation", "Complete teaching orientation", "Review the orientation for instructors.", false, 8),
            ("notification-preferences", "Configure notifications", "Choose which teaching notifications you receive.", false, 9),
            ("course-guide", "Review course creation guide", "Learn the course and curriculum workflow.", true, 10),
            ("explore-dashboard", "Explore instructor dashboard", "Open the dashboard and review available workspace areas.", false, 11)
        ];
        foreach (var task in tasks)
        {
            onboarding.Tasks.Add(new InstructorOnboardingTask
            {
                Id = Guid.NewGuid(),
                OnboardingId = onboarding.Id,
                TaskKey = task.Key,
                Title = task.Title,
                Description = task.Description,
                IsRequired = task.Required,
                SortOrder = task.Order
            });
        }
        return onboarding;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);
}

public sealed record InstructorOnboardingTaskUpdate(bool IsCompleted);
