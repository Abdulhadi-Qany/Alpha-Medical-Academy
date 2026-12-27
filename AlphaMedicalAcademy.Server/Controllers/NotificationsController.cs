using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController(
    ApplicationDbContext dbContext,
    NotificationPreferenceService preferenceService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMine([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? category = null, [FromQuery] bool includeArchived = false,
        [FromQuery] string? search = null, [FromQuery] string? priority = null,
        [FromQuery] string? readStatus = null, [FromQuery] DateTimeOffset? fromUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Page must be positive and pageSize must be between 1 and 50."
            });
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var query = dbContext.InAppNotifications.AsNoTracking()
            .Where(notification => notification.RecipientUserId == userId);
        if (!includeArchived) query = query.Where(notification => !notification.IsArchived);
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(notification => notification.Category == category);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(notification =>
                notification.Title.Contains(term) || notification.Message.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(priority))
            query = query.Where(notification => notification.Priority == priority);
        if (string.Equals(readStatus, "unread", StringComparison.OrdinalIgnoreCase))
            query = query.Where(notification => notification.ReadAtUtc == null);
        else if (string.Equals(readStatus, "read", StringComparison.OrdinalIgnoreCase))
            query = query.Where(notification => notification.ReadAtUtc != null);
        if (fromUtc.HasValue)
            query = query.Where(notification => notification.CreatedAtUtc >= fromUtc.Value);

        var stats = await query.GroupBy(_ => 1)
            .Select(group => new
            {
                TotalCount = group.Count(),
                UnreadCount = group.Count(notification => notification.ReadAtUtc == null)
            })
            .FirstOrDefaultAsync(cancellationToken);
        var totalCount = stats?.TotalCount ?? 0;
        var unreadCount = stats?.UnreadCount ?? 0;
        var items = await query.OrderByDescending(notification => notification.CreatedAtUtc)
            .ThenByDescending(notification => notification.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(notification => new NotificationResponse(notification.Id, notification.Type,
                notification.Title, notification.Message, notification.Link, notification.Category,
                notification.Priority, notification.IsArchived, notification.CreatedAtUtc, notification.ReadAtUtc))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new NotificationPageResponse(items, page, pageSize, totalCount, unreadCount));
    }

    [HttpGet("preview")]
    public async Task<IActionResult> GetPreview(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var notifications = dbContext.InAppNotifications.AsNoTracking()
            .Where(notification => notification.RecipientUserId == userId && !notification.IsArchived);
        var unreadCount = await notifications.CountAsync(notification => notification.ReadAtUtc == null, cancellationToken);
        var totalCount = await notifications.CountAsync(cancellationToken);
        var latest = await notifications
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Select(notification => (DateTimeOffset?)notification.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        var latestUnread = await notifications
            .Where(notification => notification.ReadAtUtc == null)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Select(notification => (DateTimeOffset?)notification.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new NotificationPreviewResponse(userId, unreadCount, totalCount, latestUnread,
            latest ?? DateTimeOffset.UtcNow));
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var count = await dbContext.InAppNotifications.AsNoTracking()
            .CountAsync(notification => notification.RecipientUserId == userId
                && notification.ReadAtUtc == null && !notification.IsArchived, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new UnreadCountResponse(count));
    }

    [HttpGet("preferences")]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var preferences = await preferenceService.GetAsync(userId, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(preferences);
    }

    [HttpGet("channel-status")]
    public async Task<IActionResult> GetChannelStatus(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var status = await preferenceService.GetChannelStatusAsync(userId, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(status);
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> SavePreferences(
        [FromBody] IReadOnlyList<NotificationPreferenceDto> preferences,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (preferences is null || preferences.Count == 0)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "At least one category preference is required."
            });
        await preferenceService.SaveAsync(userId, preferences, cancellationToken);
        return NoContent();
    }

    [HttpPost("unsubscribe")]
    public async Task<IActionResult> Unsubscribe(
        [FromBody] UnsubscribeRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!Enum.TryParse<NotificationCategory>(request.Category, true, out var category) ||
            !Enum.TryParse<NotificationChannel>(request.Channel, true, out var channel))
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid category or channel." });
        }
        await preferenceService.UnsubscribeAsync(userId, category, channel, request.Reason, cancellationToken);
        return NoContent();
    }

    [HttpPost("resubscribe")]
    public async Task<IActionResult> Resubscribe(
        [FromBody] ResubscribeRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!Enum.TryParse<NotificationCategory>(request.Category, true, out var category) ||
            !Enum.TryParse<NotificationChannel>(request.Channel, true, out var channel))
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid category or channel." });
        }
        await preferenceService.ResubscribeAsync(userId, category, channel, cancellationToken);
        return NoContent();
    }

    [HttpPost("consent")]
    public async Task<IActionResult> SetConsent(
        [FromBody] ConsentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!Enum.TryParse<NotificationCategory>(request.Category, true, out var category) ||
            !Enum.TryParse<NotificationChannel>(request.Channel, true, out var channel))
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid category or channel." });
        }
        await preferenceService.SetConsentAsync(userId, category, channel, request.Granted, request.Source, cancellationToken);
        return NoContent();
    }

    [HttpPut("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid notificationId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var notification = await dbContext.InAppNotifications.SingleOrDefaultAsync(
            item => item.Id == notificationId && item.RecipientUserId == userId, cancellationToken);
        if (notification is null) return NotFound();
        notification.ReadAtUtc ??= DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var unread = await dbContext.InAppNotifications
            .Where(item => item.RecipientUserId == userId && item.ReadAtUtc == null && !item.IsArchived)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var notification in unread) notification.ReadAtUtc = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{notificationId:guid}/archive")]
    public async Task<IActionResult> Archive(Guid notificationId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var notification = await dbContext.InAppNotifications.SingleOrDefaultAsync(
            item => item.Id == notificationId && item.RecipientUserId == userId, cancellationToken);
        if (notification is null) return NotFound();
        notification.IsArchived = true;
        notification.ArchivedAtUtc ??= DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{notificationId:guid}")]
    public async Task<IActionResult> Delete(Guid notificationId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var notification = await dbContext.InAppNotifications.SingleOrDefaultAsync(
            item => item.Id == notificationId && item.RecipientUserId == userId, cancellationToken);
        if (notification is null) return NotFound();
        dbContext.InAppNotifications.Remove(notification);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{notificationId:guid}/unread")]
    public async Task<IActionResult> MarkUnread(Guid notificationId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var notification = await dbContext.InAppNotifications.SingleOrDefaultAsync(
            item => item.Id == notificationId && item.RecipientUserId == userId, cancellationToken);
        if (notification is null) return NotFound();
        notification.ReadAtUtc = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> Bulk([FromBody] BulkNotificationRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (request is null || request.NotificationIds is null || request.NotificationIds.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "At least one notification is required." });
        var action = request.Action?.Trim().ToLowerInvariant();
        if (action is not ("read" or "unread" or "archive" or "delete"))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unsupported bulk action." });

        var ids = request.NotificationIds.Distinct().ToList();
        var notifications = await dbContext.InAppNotifications
            .Where(item => item.RecipientUserId == userId && ids.Contains(item.Id))
            .ToListAsync(cancellationToken);
        if (notifications.Count != ids.Count) return NotFound();

        var now = DateTimeOffset.UtcNow;
        foreach (var notification in notifications)
        {
            switch (action)
            {
                case "read": notification.ReadAtUtc ??= now; break;
                case "unread": notification.ReadAtUtc = null; break;
                case "archive": notification.IsArchived = true; notification.ArchivedAtUtc ??= now; break;
                case "delete": dbContext.InAppNotifications.Remove(notification); break;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record NotificationResponse(Guid Id, string Type, string Title, string Message,
        string? Link, string Category, string Priority, bool IsArchived,
        DateTimeOffset CreatedAtUtc, DateTimeOffset? ReadAtUtc);

    public sealed record NotificationPageResponse(IReadOnlyCollection<NotificationResponse> Items,
        int Page, int PageSize, int TotalCount, int UnreadCount);

    public sealed record UnreadCountResponse(int Count);
    public sealed record BulkNotificationRequest(string Action, IReadOnlyList<Guid> NotificationIds);
    public sealed record NotificationPreviewResponse(Guid StudentUserId, int UnreadCount, int TotalCount,
        DateTimeOffset? LatestUnreadAtUtc, DateTimeOffset LatestAtUtc);

    public sealed record UnsubscribeRequest(string Category, string Channel, string? Reason);

    public sealed record ResubscribeRequest(string Category, string Channel);

    public sealed record ConsentRequest(string Category, string Channel, bool Granted, string? Source);
}