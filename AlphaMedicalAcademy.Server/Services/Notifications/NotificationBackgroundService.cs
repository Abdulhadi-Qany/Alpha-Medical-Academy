using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

// Periodically dispatches queued email/SMS/web-push deliveries with retry/backoff,
// and raises scheduled exam reminders for upcoming exams.
public sealed class NotificationBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<NotificationOptions> options,
    ILogger<NotificationBackgroundService> logger) : BackgroundService
{
    private readonly NotificationOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, _options.DispatchIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<INotificationService>();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await service.DispatchPendingAsync(stoppingToken);
                await DispatchExamRemindersAsync(dbContext, service, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Notification dispatch cycle failed.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task DispatchExamRemindersAsync(
        ApplicationDbContext dbContext,
        INotificationService service,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var windowEnd = now.AddHours(Math.Max(1, _options.ReminderWindowHours));

        var exams = await dbContext.Exams.AsNoTracking()
            .Where(exam => exam.AvailableFromUtc > now && exam.AvailableFromUtc <= windowEnd)
            .Select(exam => new { exam.Id, exam.Title, exam.CourseId, exam.AvailableFromUtc })
            .ToListAsync(cancellationToken);

        foreach (var exam in exams)
        {
            var studentIds = await dbContext.Enrollments.AsNoTracking()
                .Where(enrollment => enrollment.CourseId == exam.CourseId
                    && (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Completed))
                .Select(enrollment => enrollment.StudentUserId)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var studentId in studentIds)
            {
                await service.NotifyAsync(studentId, NotificationCategory.ExamReminder,
                    "Exam starting soon",
                    $"{exam.Title} opens {exam.AvailableFromUtc:u}.",
                    link: $"/student/courses/{exam.CourseId}", type: "ExamReminder",
                    dedupeKey: $"exam-reminder:{exam.Id}", channels: [NotificationChannel.InApp],
                    cancellationToken: cancellationToken);
            }
        }
    }
}