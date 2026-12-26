using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/settings")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorSupportController(
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : ControllerBase
{
    private bool TryGetUserId(out Guid userId)
    {
        var idClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContextAccessor.HttpContext?.User.FindFirstValue("sub");
        return Guid.TryParse(idClaim, out userId);
    }

    [HttpPost("support")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> CreateSupportRequest([FromBody] SupportRequestRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await dbContext.Users.FindAsync([userId], cancellationToken);
        if (user is null) return NotFound();
        
        var supportRequest = new SupportRequest
        {
            UserId = userId,
            Subject = request.Subject,
            Description = request.Description,
            Category = request.Category,
            Priority = request.Priority,
            DiagnosticInfoJson = request.IncludeDiagnostics ? GetDiagnosticInfo(userId) : null
        };
        
        dbContext.SupportRequests.Add(supportRequest);
        await dbContext.SaveChangesAsync(cancellationToken);
        
        // TODO: Send notification to support team
        
        return CreatedAtAction(nameof(GetSupportRequest), new { id = supportRequest.Id }, supportRequest);
    }

    [HttpGet("support")]
    public async Task<IActionResult> GetSupportRequests([FromQuery] string? status = null, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var query = dbContext.SupportRequests.Where(r => r.UserId == userId);
        
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status == status);
        }
        
        var requests = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        
        return Ok(requests);
    }

    [HttpGet("support/{id:guid}")]
    public async Task<IActionResult> GetSupportRequest(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var request = await dbContext.SupportRequests
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, cancellationToken);
        if (request is null) return NotFound();
        
        return Ok(request);
    }

    private string GetDiagnosticInfo(Guid userId)
    {
        var info = new
        {
            UserId = userId,
            Timestamp = DateTimeOffset.UtcNow,
            UserAgent = httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString(),
            BrowserInfo = "Captured on client side" // Client should send this
        };
        return System.Text.Json.JsonSerializer.Serialize(info);
    }

    public sealed record SupportRequestRequest(
        [Required, StringLength(200)] string Subject,
        [Required, StringLength(5000)] string Description,
        [StringLength(50)] string Category = "General",
        [StringLength(20)] string Priority = "Normal",
        bool IncludeDiagnostics = true);
}