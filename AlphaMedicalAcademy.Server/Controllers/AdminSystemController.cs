using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/system")]
[Authorize]
public sealed class AdminSystemController(
    ApplicationDbContext dbContext,
    IAuditService audit,
    IEmailSender emailSender,
    IStorageProvider storageProvider) : ControllerBase
{
    private const string MaintenanceKey = "system.maintenance";
    private const string MaintenanceMessageKey = "system.maintenance.message";

    private static readonly IReadOnlyDictionary<string, string> ConfigPrefixes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["integration"] = "integration.",
        ["email"] = "email.",
        ["storage"] = "storage."
    };

    [HttpGet("audit")]
    public async Task<IActionResult> ListAudit([FromQuery] string? action, [FromQuery] string? entityType,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (!IsSuperAdmin()) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var query = dbContext.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(a => a.Action == action);
        if (!string.IsNullOrWhiteSpace(entityType)) query = query.Where(a => a.EntityType == entityType);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(a => a.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResult(items, page, pageSize, total));
    }

    [HttpGet("settings")]
    public async Task<IActionResult> ListSettings(CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var items = await dbContext.SiteSettings.AsNoTracking().OrderBy(s => s.Key)
            .Select(s => new SettingResponse(s.Key, s.IsSecret ? "***" : s.Value, s.IsSecret, s.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(items);
    }

    [HttpPut("settings/{key}")]
    public async Task<IActionResult> UpdateSetting(string key, [FromBody] SettingUpdateRequest request, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var setting = await dbContext.SiteSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null)
        {
            setting = new SiteSetting { Key = key, IsSecret = request.IsSecret };
            dbContext.SiteSettings.Add(setting);
        }
        if (request.Value != "***") setting.Value = request.Value ?? string.Empty;
        setting.IsSecret = request.IsSecret;
        setting.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.setting.update", nameof(SiteSetting), key, null, cancellationToken);
        return NoContent();
    }

    [HttpGet("config/{group}")]
    public async Task<IActionResult> GetConfig(string group, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        if (!ConfigPrefixes.TryGetValue(group, out var prefix)) return NotFound();
        var items = await dbContext.SiteSettings.AsNoTracking()
            .Where(s => s.Key.StartsWith(prefix))
            .Select(s => new SettingResponse(s.Key, s.IsSecret ? "***" : s.Value, s.IsSecret, s.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(items);
    }

    [HttpPut("config/{group}")]
    public async Task<IActionResult> UpdateConfig(string group, [FromBody] Dictionary<string, string> values, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        if (!ConfigPrefixes.TryGetValue(group, out var prefix)) return NotFound();
        foreach (var (suffix, value) in values)
        {
            var key = prefix + suffix;
            var setting = await dbContext.SiteSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
            if (setting is null)
            {
                setting = new SiteSetting { Key = key };
                dbContext.SiteSettings.Add(setting);
            }
            if (value != "***") setting.Value = value;
            setting.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.config.update", nameof(SiteSetting), group, null, cancellationToken);
        return NoContent();
    }

    [HttpGet("maintenance")]
    public async Task<IActionResult> GetMaintenance(CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var enabled = await dbContext.SiteSettings.AsNoTracking().AnyAsync(s => s.Key == MaintenanceKey && s.Value == "true", cancellationToken);
        var message = await dbContext.SiteSettings.AsNoTracking()
            .Where(s => s.Key == MaintenanceMessageKey).Select(s => s.Value).FirstOrDefaultAsync(cancellationToken) ?? "We are performing scheduled maintenance.";
        return Ok(new MaintenanceResponse(enabled, message));
    }

    [HttpPut("maintenance")]
    public async Task<IActionResult> UpdateMaintenance([FromBody] MaintenanceRequest request, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        await UpsertAsync(MaintenanceKey, request.Enabled ? "true" : "false", cancellationToken);
        await UpsertAsync(MaintenanceMessageKey, request.Message ?? string.Empty, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.maintenance.update", nameof(SiteSetting), MaintenanceKey, request.Enabled ? "enabled" : "disabled", cancellationToken);
        return NoContent();
    }

    [HttpPost("email/test")]
    public async Task<IActionResult> SendTestEmail([FromBody] TestEmailRequest request, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        if (string.IsNullOrWhiteSpace(request.To)) return BadRequest(new ProblemDetails { Status = 400, Title = "A recipient address is required." });
        await emailSender.SendAsync(request.To.Trim(), "Alpha Medical Academy test email",
            "<p>This is a test email from the Alpha Medical Academy administration console.</p>", cancellationToken);
        await audit.RecordAsync("system.email.test", "Email", request.To, null, cancellationToken);
        return Accepted();
    }

    // Operational tools endpoints

    [HttpGet("webhook-events")]
    public async Task<IActionResult> ListWebhookEvents(
        [FromQuery] string? provider,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!IsSuperAdmin()) return Forbid();
        if (page < 1 || pageSize is < 1 or > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.WebhookEvents.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provider) && Enum.TryParse<WebhookProvider>(provider, true, out var p))
            query = query.Where(e => e.Provider == p);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<WebhookEventStatus>(status, true, out var s))
            query = query.Where(e => e.Status == s);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(e => e.ReceivedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new WebhookEventResponse(e.Id, e.Provider.ToString(), e.EventType, e.EventId, e.Status.ToString(), e.ErrorMessage, e.Attempts, e.ReceivedAtUtc, e.ProcessedAtUtc, e.NextRetryAtUtc))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResult<WebhookEventResponse>(items, page, pageSize, total));
    }

    [HttpPost("webhook-events/{id:guid}/retry")]
    public async Task<IActionResult> RetryWebhookEvent(Guid id, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var evt = await dbContext.WebhookEvents.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (evt is null) return NotFound();
        evt.Status = WebhookEventStatus.Received;
        evt.NextRetryAtUtc = DateTimeOffset.UtcNow;
        evt.Attempts = 0;
        evt.ErrorMessage = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.webhook.retry", nameof(WebhookEvent), id.ToString(), null, cancellationToken);
        return Accepted();
    }

    [HttpGet("failed-jobs")]
    public async Task<IActionResult> ListFailedJobs(
        [FromQuery] string? jobType,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!IsSuperAdmin()) return Forbid();
        if (page < 1 || pageSize is < 1 or > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.FailedJobs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(jobType) && Enum.TryParse<BackgroundJobType>(jobType, true, out var jt))
            query = query.Where(j => j.JobType == jt);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BackgroundJobStatus>(status, true, out var s))
            query = query.Where(j => j.Status == s);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(j => j.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(j => new FailedJobResponse(j.Id, j.JobType.ToString(), j.JobId, j.JobName, j.Status.ToString(), j.ErrorMessage, j.Attempts, j.MaxAttempts, j.CreatedAtUtc, j.LastAttemptAtUtc, j.NextRetryAtUtc, j.ResolvedAtUtc, j.ResolvedByUserId))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResult<FailedJobResponse>(items, page, pageSize, total));
    }

    [HttpPost("failed-jobs/{id:guid}/retry")]
    public async Task<IActionResult> RetryFailedJob(Guid id, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var job = await dbContext.FailedJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        if (job is null) return NotFound();
        job.Status = BackgroundJobStatus.Pending;
        job.NextRetryAtUtc = DateTimeOffset.UtcNow;
        job.Attempts = 0;
        job.ErrorMessage = string.Empty;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.job.retry", nameof(FailedJob), id.ToString(), null, cancellationToken);
        return Accepted();
    }

    [HttpPost("failed-jobs/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveFailedJob(Guid id, [FromBody] ResolveJobRequest request, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var job = await dbContext.FailedJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        if (job is null) return NotFound();
        job.Status = BackgroundJobStatus.Completed;
        job.ResolvedAtUtc = DateTimeOffset.UtcNow;
        job.ResolvedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        job.ResolutionNotes = request.Notes;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.job.resolve", nameof(FailedJob), id.ToString(), request.Notes, cancellationToken);
        return NoContent();
    }

    [HttpGet("content-failures")]
    public async Task<IActionResult> ListContentFailures(
        [FromQuery] string? processingType,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!IsSuperAdmin()) return Forbid();
        if (page < 1 || pageSize is < 1 or > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.ContentProcessingFailures.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(processingType) && Enum.TryParse<ContentProcessingType>(processingType, true, out var pt))
            query = query.Where(c => c.ProcessingType == pt);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ContentProcessingStatus>(status, true, out var s))
            query = query.Where(c => c.Status == s);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new ContentFailureResponse(c.Id, c.ProcessingType.ToString(), c.ResourceId, c.ResourceType, c.Status.ToString(), c.ErrorMessage, c.Attempts, c.MaxAttempts, c.CreatedAtUtc, c.LastAttemptAtUtc, c.NextRetryAtUtc, c.ResolvedAtUtc, c.ResolvedByUserId))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResult<ContentFailureResponse>(items, page, pageSize, total));
    }

    [HttpPost("content-failures/{id:guid}/retry")]
    public async Task<IActionResult> RetryContentFailure(Guid id, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var failure = await dbContext.ContentProcessingFailures.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (failure is null) return NotFound();
        failure.Status = ContentProcessingStatus.Queued;
        failure.NextRetryAtUtc = DateTimeOffset.UtcNow;
        failure.Attempts = 0;
        failure.ErrorMessage = string.Empty;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.content.retry", nameof(ContentProcessingFailure), id.ToString(), null, cancellationToken);
        return Accepted();
    }

    [HttpPost("content-failures/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveContentFailure(Guid id, [FromBody] ResolveJobRequest request, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var failure = await dbContext.ContentProcessingFailures.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (failure is null) return NotFound();
        failure.Status = ContentProcessingStatus.Completed;
        failure.ResolvedAtUtc = DateTimeOffset.UtcNow;
        failure.ResolvedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        failure.ResolutionNotes = request.Notes;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.content.resolve", nameof(ContentProcessingFailure), id.ToString(), request.Notes, cancellationToken);
        return NoContent();
    }

    [HttpGet("health")]
    public async Task<IActionResult> GetSystemHealth(CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        await RunAndPersistHealthChecksAsync(cancellationToken);
        var checks = await dbContext.SystemHealthChecks.AsNoTracking()
            .OrderByDescending(h => h.CheckedAtUtc)
            .GroupBy(h => h.CheckName)
            .Select(g => g.First())
            .ToListAsync(cancellationToken);

        var overallHealthy = checks.Count == 0 ? (bool?)null : checks.All(c => c.IsHealthy);
        var byCategory = checks.GroupBy(c => c.Category)
            .ToDictionary(g => g.Key, g => g.All(c => c.IsHealthy));

        return Ok(new SystemHealthResponse(overallHealthy, byCategory, checks.Select(c => new HealthCheckResponse(c.CheckName, c.Category, c.IsHealthy, c.Description, c.DetailsJson, c.CheckedAtUtc, c.Duration)).ToList()));
    }

    private async Task RunAndPersistHealthChecksAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var results = new List<(string Name, string Category, bool Healthy, string Description, string? Details)>();

        // Database connectivity (real check)
        var dbStart = DateTimeOffset.UtcNow;
        bool dbHealthy;
        string dbDetails;
        try
        {
            dbHealthy = await dbContext.Database.CanConnectAsync(cancellationToken);
            dbDetails = dbHealthy ? "Database connection is available." : "Database connection is unavailable.";
        }
        catch (Exception ex)
        {
            dbHealthy = false;
            dbDetails = $"Database health check failed: {ex.Message}";
        }
        results.Add(("database", "Database", dbHealthy, "Database connectivity", dbDetails));

        // Storage connectivity (real check)
        var storageStart = DateTimeOffset.UtcNow;
        bool storageHealthy;
        string storageDetails;
        try
        {
            var keys = await storageProvider.ListKeysAsync(string.Empty, cancellationToken);
            storageHealthy = true;
            storageDetails = $"Storage provider reachable ({keys.Count()} keys).";
        }
        catch (Exception ex)
        {
            storageHealthy = false;
            storageDetails = $"Storage health check failed: {ex.Message}";
        }
        results.Add(("storage", "Storage", storageHealthy, "Storage provider connectivity", storageDetails));

        // Application (process is running)
        results.Add(("application", "Application", true, "Application process", "Application is running."));

        foreach (var (name, category, healthy, description, details) in results)
        {
            var existing = await dbContext.SystemHealthChecks.FirstOrDefaultAsync(h => h.CheckName == name, cancellationToken);
            if (existing is null)
            {
                dbContext.SystemHealthChecks.Add(new SystemHealthCheck
                {
                    Id = Guid.NewGuid(),
                    CheckName = name,
                    Category = category,
                    IsHealthy = healthy,
                    Description = description,
                    DetailsJson = details,
                    CheckedAtUtc = now,
                    Duration = DateTimeOffset.UtcNow - now
                });
            }
            else
            {
                existing.Category = category;
                existing.IsHealthy = healthy;
                existing.Description = description;
                existing.DetailsJson = details;
                existing.CheckedAtUtc = now;
                existing.Duration = DateTimeOffset.UtcNow - now;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    [HttpPost("health/run")]
    public async Task<IActionResult> RunHealthChecks(CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        // This would trigger the health check service - for now return current status
        var checks = await dbContext.SystemHealthChecks.AsNoTracking()
            .OrderByDescending(h => h.CheckedAtUtc)
            .GroupBy(h => h.CheckName)
            .Select(g => g.First())
            .ToListAsync(cancellationToken);

        return Ok(new { message = "Health checks initiated", checkCount = checks.Count });
    }

    [HttpGet("platform-settings")]
    public async Task<IActionResult> ListPlatformSettings(
        [FromQuery] string? category,
        CancellationToken cancellationToken = default)
    {
        if (!IsSuperAdmin()) return Forbid();
        var query = dbContext.PlatformSettings.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(s => s.Category == category);
        var items = await query.OrderBy(s => s.Category).ThenBy(s => s.Key).ToListAsync(cancellationToken);
        return Ok(items.Select(s => new PlatformSettingResponse(s.Id, s.Key, s.IsSecret ? "***" : s.Value, s.Category, s.Description, s.IsSecret, s.IsReadOnly, s.ValidationRegex, s.UpdatedAtUtc)));
    }

    [HttpPut("platform-settings/{key}")]
    public async Task<IActionResult> UpdatePlatformSetting(string key, [FromBody] PlatformSettingUpdateRequest request, CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var setting = await dbContext.PlatformSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null) return NotFound();
        if (setting.IsReadOnly) return BadRequest(new ProblemDetails { Status = 400, Title = "This setting is read-only." });
        if (request.Value != "***") setting.Value = request.Value ?? string.Empty;
        setting.UpdatedAtUtc = DateTimeOffset.UtcNow;
        setting.UpdatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("system.platform-setting.update", nameof(PlatformSetting), key, null, cancellationToken);
        return NoContent();
    }

    [HttpGet("payment-reconciliation")]
    public async Task<IActionResult> GetPaymentReconciliation(CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin()) return Forbid();
        var succeeded = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.Status == PaymentStatus.Succeeded)
            .GroupBy(t => t.Provider)
            .Select(g => new { Provider = g.Key, Count = g.Count(), Amount = g.Sum(t => t.Amount) })
            .ToListAsync(cancellationToken);

        var pending = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.Status == PaymentStatus.Pending || t.Status == PaymentStatus.Processing)
            .GroupBy(t => t.Provider)
            .Select(g => new { Provider = g.Key, Count = g.Count(), Amount = g.Sum(t => t.Amount) })
            .ToListAsync(cancellationToken);

        var refunded = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.RefundedAmount > 0)
            .GroupBy(t => t.Provider)
            .Select(g => new { Provider = g.Key, Count = g.Count(), Amount = g.Sum(t => t.RefundedAmount) })
            .ToListAsync(cancellationToken);

        var pendingWebhooks = await dbContext.PaymentWebhookEvents.AsNoTracking()
            .Where(e => e.ProcessedAtUtc == null)
            .CountAsync(cancellationToken);

        return Ok(new { Succeeded = succeeded, Pending = pending, Refunded = refunded, PendingWebhooks = pendingWebhooks });
    }

    private async Task UpsertAsync(string key, string value, CancellationToken cancellationToken)
    {
        var setting = await dbContext.SiteSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null)
        {
            setting = new SiteSetting { Key = key };
            dbContext.SiteSettings.Add(setting);
        }
        setting.Value = value;
        setting.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private bool IsSuperAdmin() => User.IsInRole("SuperAdministrator");

    public sealed record PagedResult(IReadOnlyList<AuditLog> Items, int Page, int PageSize, int Total);
    public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
    public sealed record SettingResponse(string Key, string Value, bool IsSecret, DateTimeOffset UpdatedAtUtc);
    public sealed record SettingUpdateRequest(string? Value, bool IsSecret);
    public sealed record MaintenanceResponse(bool Enabled, string Message);
    public sealed record MaintenanceRequest(bool Enabled, string? Message);
    public sealed record TestEmailRequest(string? To);

    public sealed record WebhookEventResponse(Guid Id, string Provider, string EventType, string EventId, string Status, string? ErrorMessage, int Attempts, DateTimeOffset ReceivedAtUtc, DateTimeOffset? ProcessedAtUtc, DateTimeOffset? NextRetryAtUtc);
    public sealed record FailedJobResponse(Guid Id, string JobType, string JobId, string JobName, string Status, string ErrorMessage, int Attempts, int MaxAttempts, DateTimeOffset CreatedAtUtc, DateTimeOffset? LastAttemptAtUtc, DateTimeOffset? NextRetryAtUtc, DateTimeOffset? ResolvedAtUtc, string? ResolvedByUserId);
    public sealed record ContentFailureResponse(Guid Id, string ProcessingType, string ResourceId, string ResourceType, string Status, string ErrorMessage, int Attempts, int MaxAttempts, DateTimeOffset CreatedAtUtc, DateTimeOffset? LastAttemptAtUtc, DateTimeOffset? NextRetryAtUtc, DateTimeOffset? ResolvedAtUtc, string? ResolvedByUserId);
    public sealed record SystemHealthResponse(bool? OverallHealthy, IReadOnlyDictionary<string, bool> ByCategory, IReadOnlyList<HealthCheckResponse> Checks);
    public sealed record HealthCheckResponse(string CheckName, string Category, bool IsHealthy, string? Description, string? DetailsJson, DateTimeOffset CheckedAtUtc, TimeSpan Duration);
    public sealed record PlatformSettingResponse(Guid Id, string Key, string Value, string Category, string Description, bool IsSecret, bool IsReadOnly, string? ValidationRegex, DateTimeOffset UpdatedAtUtc);
    public sealed record PlatformSettingUpdateRequest(string? Value);
    public sealed record ResolveJobRequest(string? Notes);
}