using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

public sealed class NotificationService(
    ApplicationDbContext dbContext,
    NotificationPreferenceService preferenceService,
    IReadOnlyDictionary<NotificationChannel, INotificationChannelProvider> providers,
    IHubContext<MessagingHub> hub,
    IOptions<NotificationOptions> options,
    ILogger<NotificationService> logger) : INotificationService
{
    private readonly NotificationOptions _options = options.Value;

    public async Task<Guid?> NotifyAsync(
        Guid userId,
        NotificationCategory category,
        string title,
        string message,
        string? link = null,
        string? type = null,
        string? dedupeKey = null,
        string? emailTemplateKey = null,
        string priority = "normal",
        DateTimeOffset? scheduledForUtc = null,
        IReadOnlyList<NotificationChannel>? channels = null,
        CancellationToken cancellationToken = default)
    {
        var recipient = await dbContext.Users.AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
        if (recipient is null)
        {
            logger.LogWarning("Notification skipped: user {UserId} not found.", userId);
            return null;
        }

        if (!string.IsNullOrWhiteSpace(dedupeKey))
        {
            var existing = await dbContext.InAppNotifications.AsNoTracking()
                .FirstOrDefaultAsync(item => item.RecipientUserId == userId && item.DedupeKey == dedupeKey,
                    cancellationToken);
            if (existing is not null) return existing.Id;
        }

        var notification = new InAppNotification
        {
            RecipientUserId = userId,
            Type = type ?? category.ToString(),
            Title = title,
            Message = message,
            Link = link,
            Category = category.ToString(),
            Priority = priority,
            DedupeKey = dedupeKey,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.InAppNotifications.Add(notification);

        var dispatch = new NotificationDispatch(
            userId, recipient.Email, recipient.PhoneNumber, recipient.FirstName, recipient.LastName,
            category, title, message, link, emailTemplateKey);

        var effectiveFrom = scheduledForUtc ?? DateTimeOffset.UtcNow;
        var candidateChannels = channels ?? new[] { NotificationChannel.Email, NotificationChannel.Sms, NotificationChannel.WebPush };
        foreach (var channel in candidateChannels)
        {
            if (channel == NotificationChannel.InApp) continue;
            if (!await preferenceService.IsChannelEnabledAsync(userId, category, channel, cancellationToken)) continue;
            dbContext.NotificationDeliveryJobs.Add(new NotificationDeliveryJob
            {
                NotificationId = notification.Id,
                Channel = channel,
                Status = NotificationDeliveryStatus.Pending,
                MaxAttempts = Math.Max(1, _options.MaxAttempts),
                NextAttemptAtUtc = effectiveFrom
            });
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (!string.IsNullOrWhiteSpace(dedupeKey))
        {
            // A concurrent request inserted the same dedupe key first; return the winner.
            dbContext.ChangeTracker.Clear();
            var winner = await dbContext.InAppNotifications.AsNoTracking()
                .FirstOrDefaultAsync(item => item.RecipientUserId == userId && item.DedupeKey == dedupeKey,
                    cancellationToken);
            if (winner is not null) return winner.Id;
            throw;
        }

        await hub.Clients.Group(MessagingHub.UserGroup(userId)).SendAsync(
            "notificationReceived",
            new { id = notification.Id, title, message, link, category = category.ToString(), createdAtUtc = notification.CreatedAtUtc },
            cancellationToken);

        logger.LogInformation(
            "Notification {Category} created for user {UserId} (dedupe {DedupeKey}).",
            category, userId, dedupeKey ?? "none");
        return notification.Id;
    }

    public async Task<int> DispatchPendingAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var jobs = await dbContext.NotificationDeliveryJobs
            .Where(job => job.Status == NotificationDeliveryStatus.Pending && job.NextAttemptAtUtc <= now)
            .OrderBy(job => job.NextAttemptAtUtc)
            .Take(Math.Max(1, _options.DispatchBatchSize))
            .ToListAsync(cancellationToken);
        if (jobs.Count == 0) return 0;

        // Batch-load related data once to avoid per-job queries.
        var notificationIds = jobs.Select(job => job.NotificationId).Distinct().ToList();
        var notifications = await dbContext.InAppNotifications.AsNoTracking()
            .Where(notification => notificationIds.Contains(notification.Id))
            .ToDictionaryAsync(notification => notification.Id, cancellationToken);
        var userIds = notifications.Values.Select(notification => notification.RecipientUserId).Distinct().ToList();
        var users = userIds.Count == 0
            ? new Dictionary<Guid, ApplicationUser>()
            : await dbContext.Users.AsNoTracking()
                .Where(user => userIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, cancellationToken);

        var delivered = 0;
        foreach (var job in jobs)
        {
            if (!await ClaimAsync(job, cancellationToken)) continue;
            if (await TryDeliverAsync(job, notifications, users, cancellationToken)) delivered++;
        }

        return delivered;
    }

    // Atomically transition Pending -> Processing so a concurrent dispatcher cannot claim the same job.
    private async Task<bool> ClaimAsync(NotificationDeliveryJob job, CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsRelational()) return true;
        var claimed = await dbContext.NotificationDeliveryJobs
            .Where(candidate => candidate.Id == job.Id && candidate.Status == NotificationDeliveryStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.Status, NotificationDeliveryStatus.Processing), cancellationToken);
        return claimed > 0;
    }

    private async Task<bool> TryDeliverAsync(
        NotificationDeliveryJob job,
        IReadOnlyDictionary<Guid, InAppNotification> notifications,
        IReadOnlyDictionary<Guid, ApplicationUser> users,
        CancellationToken cancellationToken)
    {
        if (!providers.TryGetValue(job.Channel, out var provider))
        {
            await FailAsync(job, "No provider registered for channel.", cancellationToken);
            return false;
        }

        if (!notifications.TryGetValue(job.NotificationId, out var notification))
        {
            job.Status = NotificationDeliveryStatus.Suppressed;
            await dbContext.SaveChangesAsync(cancellationToken);
            return false;
        }

        if (!users.TryGetValue(notification.RecipientUserId, out var recipient))
        {
            job.Status = NotificationDeliveryStatus.Suppressed;
            await dbContext.SaveChangesAsync(cancellationToken);
            return false;
        }

        var dispatch = new NotificationDispatch(
            recipient.Id, recipient.Email, recipient.PhoneNumber, recipient.FirstName, recipient.LastName,
            Enum.TryParse<NotificationCategory>(notification.Category, out var category) ? category : NotificationCategory.Other,
            notification.Title, notification.Message, notification.Link, null);

        try
        {
            var messageId = await provider.SendAsync(dispatch, cancellationToken);
            job.Attempts++;
            job.Status = NotificationDeliveryStatus.Sent;
            job.SentAtUtc = DateTimeOffset.UtcNow;
            job.ProviderMessageId = messageId;
            job.LastError = null;
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await FailAsync(job, exception.Message, CancellationToken.None);
            return false;
        }
    }

    private async Task FailAsync(NotificationDeliveryJob job, string error, CancellationToken cancellationToken)
    {
        job.Attempts++;
        job.LastError = error.Length > 2000 ? error[..2000] : error;
        if (job.Attempts >= job.MaxAttempts)
        {
            job.Status = NotificationDeliveryStatus.Failed;
        }
        else
        {
            job.Status = NotificationDeliveryStatus.Pending;
            var delay = Math.Min(_options.MaxRetryDelaySeconds,
                _options.InitialRetryDelaySeconds * Math.Pow(2, job.Attempts - 1));
            job.NextAttemptAtUtc = DateTimeOffset.UtcNow.AddSeconds(delay);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogWarning("Notification delivery {Channel} failed (attempt {Attempts}): {Error}",
            job.Channel, job.Attempts, error);
    }
}