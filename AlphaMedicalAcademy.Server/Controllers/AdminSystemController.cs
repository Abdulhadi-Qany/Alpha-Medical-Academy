using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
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
    IEmailSender emailSender) : ControllerBase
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
    public sealed record SettingResponse(string Key, string Value, bool IsSecret, DateTimeOffset UpdatedAtUtc);
    public sealed record SettingUpdateRequest(string? Value, bool IsSecret);
    public sealed record MaintenanceResponse(bool Enabled, string Message);
    public sealed record MaintenanceRequest(bool Enabled, string? Message);
    public sealed record TestEmailRequest(string? To);
}