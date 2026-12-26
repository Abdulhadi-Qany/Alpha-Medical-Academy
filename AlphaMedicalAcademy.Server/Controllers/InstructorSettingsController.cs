using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/settings")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorSettingsController(
    InstructorSettingsService settingsService,
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : ControllerBase
{
    private bool TryGetUserId(out Guid userId)
    {
        var idClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContextAccessor.HttpContext?.User.FindFirstValue("sub");
        return Guid.TryParse(idClaim, out userId);
    }

    // Account Preferences
    [HttpGet("preferences/account")]
    public async Task<IActionResult> GetAccountPreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var prefs = await settingsService.GetOrCreateAccountPreferencesAsync(userId, cancellationToken);
        return Ok(prefs);
    }

    [HttpPut("preferences/account")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateAccountPreferences([FromBody] InstructorAccountPreference input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var previous = await settingsService.GetOrCreateAccountPreferencesAsync(userId, cancellationToken);
        var previousJson = System.Text.Json.JsonSerializer.Serialize(previous);
        
        var updated = await settingsService.UpdateAccountPreferencesAsync(userId, input, cancellationToken);
        
        await settingsService.LogSettingsChangeAsync(userId, "account", "preferences", previousJson, 
            System.Text.Json.JsonSerializer.Serialize(updated), httpContextAccessor.HttpContext!, cancellationToken);
        
        return Ok(updated);
    }

    // Appearance Preferences
    [HttpGet("preferences/appearance")]
    public async Task<IActionResult> GetAppearancePreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var prefs = await settingsService.GetOrCreateAppearancePreferencesAsync(userId, cancellationToken);
        return Ok(prefs);
    }

    [HttpPut("preferences/appearance")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateAppearancePreferences([FromBody] InstructorAppearancePreference input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var previous = await settingsService.GetOrCreateAppearancePreferencesAsync(userId, cancellationToken);
        var previousJson = System.Text.Json.JsonSerializer.Serialize(previous);
        
        var updated = await settingsService.UpdateAppearancePreferencesAsync(userId, input, cancellationToken);
        
        await settingsService.LogSettingsChangeAsync(userId, "appearance", "preferences", previousJson, 
            System.Text.Json.JsonSerializer.Serialize(updated), httpContextAccessor.HttpContext!, cancellationToken);
        
        return Ok(updated);
    }

    // Localization Preferences
    [HttpGet("preferences/localization")]
    public async Task<IActionResult> GetLocalizationPreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var prefs = await settingsService.GetOrCreateLocalizationPreferencesAsync(userId, cancellationToken);
        return Ok(prefs);
    }

    [HttpPut("preferences/localization")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateLocalizationPreferences([FromBody] InstructorLocalizationPreference input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var previous = await settingsService.GetOrCreateLocalizationPreferencesAsync(userId, cancellationToken);
        var previousJson = System.Text.Json.JsonSerializer.Serialize(previous);
        
        var updated = await settingsService.UpdateLocalizationPreferencesAsync(userId, input, cancellationToken);
        
        await settingsService.LogSettingsChangeAsync(userId, "localization", "preferences", previousJson, 
            System.Text.Json.JsonSerializer.Serialize(updated), httpContextAccessor.HttpContext!, cancellationToken);
        
        return Ok(updated);
    }

    // Teaching Preferences
    [HttpGet("preferences/teaching")]
    public async Task<IActionResult> GetTeachingPreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var prefs = await settingsService.GetOrCreateTeachingPreferencesAsync(userId, cancellationToken);
        return Ok(prefs);
    }

    [HttpPut("preferences/teaching")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateTeachingPreferences([FromBody] InstructorTeachingPreference input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var previous = await settingsService.GetOrCreateTeachingPreferencesAsync(userId, cancellationToken);
        var previousJson = System.Text.Json.JsonSerializer.Serialize(previous);
        
        var updated = await settingsService.UpdateTeachingPreferencesAsync(userId, input, cancellationToken);
        
        await settingsService.LogSettingsChangeAsync(userId, "teaching", "preferences", previousJson, 
            System.Text.Json.JsonSerializer.Serialize(updated), httpContextAccessor.HttpContext!, cancellationToken);
        
        return Ok(updated);
    }

    // Workspace Preferences
    [HttpGet("preferences/workspace")]
    public async Task<IActionResult> GetWorkspacePreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var prefs = await settingsService.GetOrCreateWorkspacePreferencesAsync(userId, cancellationToken);
        return Ok(prefs);
    }

    [HttpPut("preferences/workspace")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateWorkspacePreferences([FromBody] InstructorWorkspacePreference input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var previous = await settingsService.GetOrCreateWorkspacePreferencesAsync(userId, cancellationToken);
        var previousJson = System.Text.Json.JsonSerializer.Serialize(previous);
        
        var updated = await settingsService.UpdateWorkspacePreferencesAsync(userId, input, cancellationToken);
        
        await settingsService.LogSettingsChangeAsync(userId, "workspace", "preferences", previousJson, 
            System.Text.Json.JsonSerializer.Serialize(updated), httpContextAccessor.HttpContext!, cancellationToken);
        
        return Ok(updated);
    }

    // Calendar Preferences
    [HttpGet("preferences/calendar")]
    public async Task<IActionResult> GetCalendarPreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var prefs = await settingsService.GetOrCreateCalendarPreferencesAsync(userId, cancellationToken);
        return Ok(prefs);
    }

    [HttpPut("preferences/calendar")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateCalendarPreferences([FromBody] InstructorCalendarPreference input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var previous = await settingsService.GetOrCreateCalendarPreferencesAsync(userId, cancellationToken);
        var previousJson = System.Text.Json.JsonSerializer.Serialize(previous);
        
        var updated = await settingsService.UpdateCalendarPreferencesAsync(userId, input, cancellationToken);
        
        await settingsService.LogSettingsChangeAsync(userId, "calendar", "preferences", previousJson, 
            System.Text.Json.JsonSerializer.Serialize(updated), httpContextAccessor.HttpContext!, cancellationToken);
        
        return Ok(updated);
    }

    // Communication Consent
    [HttpGet("preferences/communications")]
    public async Task<IActionResult> GetCommunicationConsent(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var consent = await settingsService.GetOrCreateCommunicationConsentAsync(userId, cancellationToken);
        return Ok(consent);
    }

    [HttpPut("preferences/communications")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateCommunicationConsent([FromBody] InstructorCommunicationConsent input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var previous = await settingsService.GetOrCreateCommunicationConsentAsync(userId, cancellationToken);
        var previousJson = System.Text.Json.JsonSerializer.Serialize(previous);
        
        var updated = await settingsService.UpdateCommunicationConsentAsync(userId, input, cancellationToken);
        
        await settingsService.LogSettingsChangeAsync(userId, "communications", "consent", previousJson, 
            System.Text.Json.JsonSerializer.Serialize(updated), httpContextAccessor.HttpContext!, cancellationToken);
        
        return Ok(updated);
    }

    // Saved Views
    [HttpGet("saved-views")]
    public async Task<IActionResult> GetSavedViews(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var views = await settingsService.GetSavedViewsAsync(userId, cancellationToken);
        return Ok(views);
    }

    [HttpPost("saved-views")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> CreateSavedView([FromBody] InstructorSavedView input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var view = await settingsService.CreateSavedViewAsync(userId, input, cancellationToken);
        return CreatedAtAction(nameof(GetSavedViews), new { id = view.Id }, view);
    }

    [HttpPut("saved-views/{viewId:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateSavedView(Guid viewId, [FromBody] InstructorSavedView input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var view = await settingsService.UpdateSavedViewAsync(userId, viewId, input, cancellationToken);
        if (view is null) return NotFound();
        return Ok(view);
    }

    [HttpDelete("saved-views/{viewId:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteSavedView(Guid viewId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var deleted = await settingsService.DeleteSavedViewAsync(userId, viewId, cancellationToken);
        if (!deleted) return NotFound();
        return NoContent();
    }

    // Settings Audit Log
    [HttpGet("audit-log")]
    public async Task<IActionResult> GetAuditLog([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        
        var query = dbContext.InstructorSettingsAuditLogs
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAtUtc);
        
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        
        return Ok(new { items, page, pageSize, total });
    }
}