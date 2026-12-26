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
    IHubContext<NotificationHub> hub,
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

        // Check quiet hours
        if (IsInQuietHours(recipient))
        {
            logger.LogInformation("Notification deferred for user {UserId} due to quiet hours.", userId);
            scheduledForUtc = GetNextQuietHoursEnd(recipient);
        }

        // Check consent for each channel
        if (channels is null)
        {
            channels = new[] { NotificationChannel.Email, NotificationChannel.Sms, NotificationChannel.WebPush, NotificationChannel.InApp };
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
            category, title, message, link, emailTemplateKey, recipient.PreferredLanguage);

        var effectiveFrom = scheduledForUtc ?? DateTimeOffset.UtcNow;
        var candidateChannels = channels.Where(c => c != NotificationChannel.InApp).ToList();
        
        foreach (var channel in candidateChannels)
        {
            // Check if user has consented and not unsubscribed
            if (!await HasConsentAndNotUnsubscribedAsync(userId, category, channel, cancellationToken)) continue;
            
            // Check preference
            if (!await preferenceService.IsChannelEnabledAsync(userId, category, channel, cancellationToken)) continue;

            // Check rate limit
            if (!await CheckRateLimitAsync(userId, channel, cancellationToken)) continue;

            dbContext.NotificationDeliveryJobs.Add(new NotificationDeliveryJob
            {
                NotificationId = notification.Id,
                Channel = channel,
                Status = NotificationDeliveryStatus.Pending,
                MaxAttempts = Math.Max(1, _options.MaxAttempts),
                NextAttemptAtUtc = effectiveFrom
            });
        }

        // Handle digest/batching for in-app notifications
        if (channels.Contains(NotificationChannel.InApp) && _options.DigestEnabled)
        {
            await QueueForDigestAsync(userId, category, notification, cancellationToken);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (!string.IsNullOrWhiteSpace(dedupeKey))
        {
            dbContext.ChangeTracker.Clear();
            var winner = await dbContext.InAppNotifications.AsNoTracking()
                .FirstOrDefaultAsync(item => item.RecipientUserId == userId && item.DedupeKey == dedupeKey,
                    cancellationToken);
            if (winner is not null) return winner.Id;
            throw;
        }

        await hub.Clients.Group(NotificationHub.UserGroup(userId)).SendAsync(
            "notificationReceived",
            new { id = notification.Id, title, message, link, category = category.ToString(), createdAtUtc = notification.CreatedAtUtc },
            cancellationToken);

        logger.LogInformation(
            "Notification {Category} created for user {UserId} (dedupe {DedupeKey}).",
            category, userId, dedupeKey ?? "none");
        return notification.Id;
    }

    private bool IsInQuietHours(ApplicationUser user)
    {
        if (!_options.QuietHoursEnabled) return false;
        
        var userTimeZone = GetUserTimeZone(user);
        var nowInUserTz = TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.UtcNow.DateTime, userTimeZone);
        var start = _options.QuietHoursStart;
        var end = _options.QuietHoursEnd;

        if (start <= end)
        {
            return nowInUserTz.TimeOfDay >= start && nowInUserTz.TimeOfDay < end;
        }
        else // Overnight quiet hours (e.g., 22:00 - 08:00)
        {
            return nowInUserTz.TimeOfDay >= start || nowInUserTz.TimeOfDay < end;
        }
    }

    private DateTimeOffset GetNextQuietHoursEnd(ApplicationUser user)
    {
        var userTimeZone = GetUserTimeZone(user);
        var nowInUserTz = TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.UtcNow.DateTime, userTimeZone);
        var end = _options.QuietHoursEnd;
        
        var nextEnd = nowInUserTz.Date.Add(end);
        if (nowInUserTz.TimeOfDay >= end)
        {
            nextEnd = nextEnd.AddDays(1);
        }
        
        return TimeZoneInfo.ConvertTimeToUtc(nextEnd, userTimeZone);
    }

    private TimeZoneInfo GetUserTimeZone(ApplicationUser user)
    {
        if (!_options.UseUserPreferredTimeZone || string.IsNullOrWhiteSpace(user.TimeZone))
        {
            return TimeZoneInfo.Utc;
        }
        
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(user.TimeZone);
        }
        catch
        {
            return TimeZoneInfo.Utc;
        }
    }

    private async Task<bool> HasConsentAndNotUnsubscribedAsync(
        Guid userId, 
        NotificationCategory category, 
        NotificationChannel channel, 
        CancellationToken cancellationToken)
    {
        // Check unsubscribe
        var unsubscribe = await dbContext.NotificationUnsubscribes.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId && u.Category == category && u.Channel == channel, cancellationToken);
        if (unsubscribe is not null) return false;

        // Check consent (if consent tracking is enabled)
        var consent = await dbContext.NotificationConsents.AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId && c.Category == category && c.Channel == channel, cancellationToken);
        if (consent is not null && !consent.IsGranted) return false;

        return true;
    }

    private async Task<bool> CheckRateLimitAsync(Guid userId, NotificationChannel channel, CancellationToken cancellationToken)
    {
        var hourAgo = DateTimeOffset.UtcNow.AddHours(-1);
        var limit = channel switch
        {
            NotificationChannel.Email => _options.EmailRateLimitPerHour,
            NotificationChannel.Sms => _options.SmsRateLimitPerHour,
            NotificationChannel.WebPush => _options.WebPushRateLimitPerHour,
            _ => int.MaxValue
        };

        if (limit <= 0) return true;

        var sentCount = await dbContext.NotificationDeliveryJobs.AsNoTracking()
            .CountAsync(j => j.Channel == channel 
                && j.Status == NotificationDeliveryStatus.Sent 
                && j.Notification.RecipientUserId == userId 
                && j.SentAtUtc >= hourAgo, cancellationToken);

        return sentCount < limit;
    }

    private async Task QueueForDigestAsync(
        Guid userId, 
        NotificationCategory category, 
        InAppNotification notification, 
        CancellationToken cancellationToken)
    {
        var existingDigest = await dbContext.NotificationDigests
            .FirstOrDefaultAsync(d => d.UserId == userId && d.Category == category.ToString() && !d.IsSent, cancellationToken);

        if (existingDigest is null)
        {
            existingDigest = new NotificationDigest
            {
                UserId = userId,
                Category = category.ToString(),
                Title = $"New {category} notifications",
                Summary = string.Empty,
                NotificationCount = 0,
                ScheduledForUtc = DateTimeOffset.UtcNow.AddMinutes(_options.DigestIntervalMinutes),
                IsSent = false
            };
            dbContext.NotificationDigests.Add(existingDigest);
        }

        existingDigest.NotificationCount++;
        existingDigest.Summary = $"{existingDigest.NotificationCount} new {category.ToString().ToLowerInvariant()} notification(s)";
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

        // Also process digests
        await ProcessDigestsAsync(cancellationToken);

        return delivered;
    }

    private async Task ProcessDigestsAsync(CancellationToken cancellationToken)
    {
        if (!_options.DigestEnabled) return;

        var now = DateTimeOffset.UtcNow;
        var dueDigests = await dbContext.NotificationDigests
            .Where(d => !d.IsSent && d.ScheduledForUtc <= now && d.NotificationCount > 0)
            .ToListAsync(cancellationToken);

        foreach (var digest in dueDigests)
        {
            var user = await dbContext.Users.FindAsync([digest.UserId], cancellationToken);
            if (user is null) continue;

            // Create a single in-app notification for the digest
            var digestNotification = new InAppNotification
            {
                RecipientUserId = digest.UserId,
                Type = "Digest",
                Title = digest.Title,
                Message = digest.Summary,
                Link = $"/student/notifications?category={digest.Category}",
                Category = digest.Category,
                Priority = "normal",
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.InAppNotifications.Add(digestNotification);

            // Send via email if enabled
            if (await preferenceService.IsChannelEnabledAsync(digest.UserId, Enum.Parse<NotificationCategory>(digest.Category), NotificationChannel.Email, cancellationToken))
            {
                var dispatch = new NotificationDispatch(
                    digest.UserId, user.Email, user.PhoneNumber, user.FirstName, user.LastName,
                    Enum.Parse<NotificationCategory>(digest.Category), digest.Title, digest.Summary, digestNotification.Link, null, user.PreferredLanguage);
                
                dbContext.NotificationDeliveryJobs.Add(new NotificationDeliveryJob
                {
                    NotificationId = digestNotification.Id,
                    Channel = NotificationChannel.Email,
                    Status = NotificationDeliveryStatus.Pending,
                    MaxAttempts = Math.Max(1, _options.MaxAttempts),
                    NextAttemptAtUtc = DateTimeOffset.UtcNow
                });
            }

            digest.IsSent = true;
            digest.SentAtUtc = DateTimeOffset.UtcNow;
        }

        if (dueDigests.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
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

        // Check deep link authorization if enabled
        if (_options.RequireDeepLinkAuthorization && !string.IsNullOrWhiteSpace(notification.Link))
        {
            if (!await ValidateDeepLinkAsync(recipient.Id, notification.Link, cancellationToken))
            {
                job.Status = NotificationDeliveryStatus.Suppressed;
                await dbContext.SaveChangesAsync(cancellationToken);
                return false;
            }
        }

        var dispatch = new NotificationDispatch(
            recipient.Id, recipient.Email, recipient.PhoneNumber, recipient.FirstName, recipient.LastName,
            Enum.TryParse<NotificationCategory>(notification.Category, out var category) ? category : NotificationCategory.Other,
            notification.Title, notification.Message, notification.Link, null, recipient.PreferredLanguage);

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

    private async Task<bool> ValidateDeepLinkAsync(Guid userId, string link, CancellationToken cancellationToken)
    {
        // Basic validation - ensure link is relative and starts with /
        if (!link.StartsWith("/")) return false;

        // Prevent directory traversal
        if (link.Contains("..")) return false;

        // Check if user has access to the resource based on link path
        // This is a simplified check - in practice you'd verify specific permissions
        // based on the link path (e.g., /student/courses/{id} -> check enrollment)
        
        var path = link.Split('?')[0].Split('#')[0]; // Remove query and hash
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0) return true; // Root path

        // Student area paths
        if (segments[0].Equals("student", StringComparison.OrdinalIgnoreCase))
        {
            // /student/notifications - always accessible to authenticated users
            if (segments.Length >= 2 && segments[1].Equals("notifications", StringComparison.OrdinalIgnoreCase))
                return true;
            
            // /student/courses/{id} - check enrollment
            if (segments.Length >= 3 && segments[1].Equals("courses", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(segments[2], out var courseId))
            {
                return await dbContext.Enrollments.AsNoTracking()
                    .AnyAsync(e => e.StudentUserId == userId && e.CourseId == courseId && e.Status == EnrollmentStatus.Active, cancellationToken);
            }
            
            // /student/assignments/{id} - check enrollment in course
            if (segments.Length >= 3 && segments[1].Equals("assignments", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(segments[2], out var assignmentId))
            {
                var assignment = await dbContext.CourseAssignments.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Id == assignmentId, cancellationToken);
                if (assignment is null) return false;
                return await dbContext.Enrollments.AsNoTracking()
                    .AnyAsync(e => e.StudentUserId == userId && e.CourseId == assignment.CourseId && e.Status == EnrollmentStatus.Active, cancellationToken);
            }

            // /student/live-classes/{id} - check enrollment
            if (segments.Length >= 3 && segments[1].Equals("live-classes", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(segments[2], out var liveClassId))
            {
                var liveClass = await dbContext.LiveClasses.AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Id == liveClassId, cancellationToken);
                if (liveClass is null) return false;
                return await dbContext.Enrollments.AsNoTracking()
                    .AnyAsync(e => e.StudentUserId == userId && e.CourseId == liveClass.CourseId && e.Status == EnrollmentStatus.Active, cancellationToken);
            }

            return true; // Default allow for student area
        }

        // Instructor area paths
        if (segments[0].Equals("instructor", StringComparison.OrdinalIgnoreCase))
        {
            var profile = await dbContext.InstructorProfiles.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
            if (profile is null) return false;

            // /instructor/courses/{id} - check assignment
            if (segments.Length >= 3 && segments[1].Equals("courses", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(segments[2], out var courseId))
            {
                return await dbContext.InstructorCourseAssignments.AsNoTracking()
                    .AnyAsync(a => a.InstructorProfileId == profile.Id && a.CourseId == courseId, cancellationToken);
            }

            return true; // Default allow for instructor area
        }

        // Admin area paths - check admin role
        if (segments[0].Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            var user = await dbContext.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return false;
            
            // Check if user has any admin role
            var userRoles = await dbContext.UserRoles.AsNoTracking()
                .Where(ur => ur.UserId == userId)
                .Join(dbContext.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                .ToListAsync(cancellationToken);
            
            return userRoles.Any(r => r != null && (r.Contains("Administrator", StringComparison.OrdinalIgnoreCase) || r.Contains("Admin", StringComparison.OrdinalIgnoreCase)));
        }

        // Public paths - allow
        if (segments[0].Equals("public", StringComparison.OrdinalIgnoreCase) ||
            segments[0].Equals("verify", StringComparison.OrdinalIgnoreCase) ||
            segments[0].Equals("health", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Default allow for other paths
        return true;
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