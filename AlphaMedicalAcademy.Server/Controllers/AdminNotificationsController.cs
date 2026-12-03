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
    INotificationService notificationService,
    EmailTemplateService emailTemplateService) : ControllerBase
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

    [HttpGet("templates")]
    public async Task<IActionResult> GetTemplates([FromQuery] string? culture = null, CancellationToken cancellationToken = default)
    {
        var templates = await emailTemplateService.GetTemplatesAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(culture))
        {
            templates = templates.Where(t => t.Culture == culture).ToList();
        }
        var result = templates.Select(t => new TemplateResponse(
            t.Id, t.Key, t.Culture, t.Subject, t.BodyHtml, t.IsActive, t.UpdatedAtUtc
        )).ToList();
        return Ok(result);
    }

    [HttpGet("templates/{key}")]
    public async Task<IActionResult> GetTemplate(string key, [FromQuery] string culture = "en", CancellationToken cancellationToken = default)
    {
        var template = await emailTemplateService.GetTemplateAsync(key, culture, cancellationToken);
        if (template is null) return NotFound();
        return Ok(new TemplateResponse(
            template.Id, template.Key, template.Culture, template.Subject, template.BodyHtml, template.IsActive, template.UpdatedAtUtc
        ));
    }

    [HttpGet("templates/{key}/versions")]
    public async Task<IActionResult> GetTemplateVersions(string key, [FromQuery] string culture = "en", CancellationToken cancellationToken = default)
    {
        var versions = await emailTemplateService.GetTemplateVersionsAsync(key, culture, cancellationToken);
        var result = versions.Select(v => new TemplateVersionResponse(
            v.Id, v.Version, v.Culture, v.Subject, v.BodyHtml, v.ChangedByUserId, v.ChangeReason, v.CreatedAtUtc
        )).ToList();
        return Ok(result);
    }

    [HttpGet("templates/{key}/preview")]
    public async Task<IActionResult> PreviewTemplate(
        string key,
        [FromQuery] string culture = "en",
        [FromQuery] string? firstName = "John",
        [FromQuery] string? lastName = "Doe",
        [FromQuery] string? title = "Sample Title",
        [FromQuery] string? message = "This is a sample message for preview.",
        [FromQuery] string? link = "/student/dashboard",
        CancellationToken cancellationToken = default)
    {
        var template = await emailTemplateService.GetTemplateAsync(key, culture, cancellationToken);
        if (template is null)
        {
            // Try fallback to English
            if (culture != "en")
            {
                template = await emailTemplateService.GetTemplateAsync(key, "en", cancellationToken);
            }
            if (template is null)
            {
                return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Template not found." });
            }
        }

        var dispatch = new NotificationDispatch(
            Guid.NewGuid(), "preview@example.com", "+1234567890", firstName, lastName,
            NotificationCategory.Account, title, message, link, key, culture);

        var rendered = await emailTemplateService.RenderAsync(key, dispatch, cancellationToken);

        return Ok(new PreviewResponse(rendered.Subject, rendered.BodyHtml));
    }

    [HttpPost("templates")]
    public async Task<IActionResult> CreateOrUpdateTemplate(
        [FromBody] TemplateRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Key))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Key is required." });

        var culture = string.IsNullOrWhiteSpace(request.Culture) ? "en" : request.Culture;
        var userId = User.FindFirst("sub")?.Value;
        var template = await emailTemplateService.UpdateTemplateAsync(
            request.Key,
            culture,
            request.Subject ?? string.Empty,
            request.BodyHtml ?? string.Empty,
            userId,
            request.ChangeReason,
            cancellationToken);

        return Ok(new TemplateResponse(
            template.Id, template.Key, template.Culture, template.Subject, template.BodyHtml, template.IsActive, template.UpdatedAtUtc
        ));
    }

    [HttpPut("templates/{key}")]
    public async Task<IActionResult> UpdateTemplate(
        string key,
        [FromBody] TemplateRequest request,
        CancellationToken cancellationToken)
    {
        var culture = string.IsNullOrWhiteSpace(request.Culture) ? "en" : request.Culture;
        var userId = User.FindFirst("sub")?.Value;
        var template = await emailTemplateService.UpdateTemplateAsync(
            key,
            culture,
            request.Subject ?? string.Empty,
            request.BodyHtml ?? string.Empty,
            userId,
            request.ChangeReason,
            cancellationToken);

        return Ok(new TemplateResponse(
            template.Id, template.Key, template.Culture, template.Subject, template.BodyHtml, template.IsActive, template.UpdatedAtUtc
        ));
    }

    public sealed record DeliveryResponse(Guid Id, Guid NotificationId, string Channel, string Status,
        int Attempts, int MaxAttempts, string? LastError, DateTimeOffset NextAttemptAtUtc,
        DateTimeOffset? SentAtUtc, DateTimeOffset CreatedAtUtc);

    public sealed record SummaryResponse(IReadOnlyDictionary<string, int> ByStatus);

    public sealed record TemplateRequest(string Key, string? Culture, string? Subject, string? BodyHtml, string? ChangeReason);

    public sealed record TemplateResponse(Guid Id, string Key, string Culture, string Subject, string BodyHtml, bool IsActive, DateTimeOffset UpdatedAtUtc);

    public sealed record TemplateVersionResponse(Guid Id, int Version, string Culture, string Subject, string BodyHtml, string? ChangedByUserId, string? ChangeReason, DateTimeOffset CreatedAtUtc);

    public sealed record PreviewResponse(string Subject, string BodyHtml);
}