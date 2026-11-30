using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Messaging;

public sealed class MessageRetentionBackgroundService(
    IServiceProvider services,
    IOptions<MessagingOptions> options,
    ILogger<MessageRetentionBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromHours(Math.Clamp(options.Value.RetentionSweepHours, 1, 168));
        using var timer = new PeriodicTimer(interval);
        do
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Message retention sweep failed.");
            }
        }
        while (await SafeWaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> SafeWaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        var retentionDays = options.Value.RetentionDays;
        if (retentionDays <= 0) return;

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cutoff = DateTimeOffset.UtcNow.AddDays(-retentionDays);

        var oldMessages = await db.Messages
            .Where(m => m.CreatedAtUtc < cutoff)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);
        if (oldMessages.Count == 0) return;

        var attachments = await db.MessageAttachments
            .Where(a => oldMessages.Contains(a.MessageId))
            .ToListAsync(cancellationToken);
        db.MessageAttachments.RemoveRange(attachments);

        var reports = await db.MessageReports
            .Where(r => r.MessageId != null && oldMessages.Contains(r.MessageId.Value))
            .ToListAsync(cancellationToken);
        db.MessageReports.RemoveRange(reports);

        db.Messages.RemoveRange(await db.Messages.Where(m => oldMessages.Contains(m.Id)).ToListAsync(cancellationToken));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Retention sweep removed {Count} messages older than {Days} days.", oldMessages.Count, retentionDays);
    }
}