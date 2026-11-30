using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/notifications")]
[Authorize(Policy = PermissionCatalog.NotificationsManage)]
public sealed class AdminNotificationsController(
    ApplicationDbContext dbContext,
    INotificationService notificationService) : ControllerBase
{
    [HttpGet("deliveries")]
    public async Task<IActionResult> GetDeliveries([FromQuery] string? status = null, [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        take = Math.Clamp(take, 1, 200);
        var query = dbContext.NotificationDeliveryJobs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<NotificationDeliveryStatus>(status, true, out var parsed))
            query = query.Where(job => job.Status == parsed);

        var items = await query.OrderByDescending(job => job.CreatedAtUtc).Take(take)
            .Select(job => new DeliveryResponse(job.Id, job.NotificationId, job.Channel.ToString(),
                job.Status.ToString(), job.Attempts, job.MaxAttempts, job.LastError,
                job.NextAttemptAtUtc, job.SentAtUtc, job.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(items);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var groups = await dbContext.NotificationDeliveryJobs.AsNoTracking()
            .GroupBy(job => job.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var byStatus = groups.ToDictionary(group => group.Status.ToString(), group => group.Count);
        Response.Headers.CacheControl = "no-store";
        return Ok(new SummaryResponse(byStatus));
    }

    [HttpPost("test/{userId:guid}")]
    public async Task<IActionResult> SendTest(Guid userId, CancellationToken cancellationToken)
    {
        var id = await notificationService.NotifyAsync(
            userId,
            NotificationCategory.Account,
            "Test notification",
            "This is a test notification from the academy administration.",
            link: "/student/notifications",
            dedupeKey: $"test:{userId}:{DateTimeOffset.UtcNow:yyyyMMddHHmmss}",
            emailTemplateKey: "welcome",
            cancellationToken: cancellationToken);
        if (id is null) return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "User not found." });
        return Accepted(new { id });
    }

    [HttpPost("deliveries/{jobId:guid}/retry")]
    public async Task<IActionResult> Retry(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await dbContext.NotificationDeliveryJobs.SingleOrDefaultAsync(item => item.Id == jobId, cancellationToken);
        if (job is null) return NotFound();
        job.Status = NotificationDeliveryStatus.Pending;
        job.Attempts = 0;
        job.NextAttemptAtUtc = DateTimeOffset.UtcNow;
        job.LastError = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Accepted();
    }

    public sealed record DeliveryResponse(Guid Id, Guid NotificationId, string Channel, string Status,
        int Attempts, int MaxAttempts, string? LastError, DateTimeOffset NextAttemptAtUtc,
        DateTimeOffset? SentAtUtc, DateTimeOffset CreatedAtUtc);

    public sealed record SummaryResponse(IReadOnlyDictionary<string, int> ByStatus);
}