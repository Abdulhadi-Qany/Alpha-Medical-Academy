using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/ai")]
[Authorize]
public sealed class AiController(IAiService ai, CourseQaService courseQa, ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("availability")]
    public async Task<IActionResult> Availability(CancellationToken cancellationToken)
    {
        var features = new List<object>();
        foreach (var (key, label) in AiFeatures.Labels)
            features.Add(new { key, label, enabled = await ai.IsEnabledAsync(key, cancellationToken) });
        return Ok(new { features });
    }

    [HttpPost("{feature}")]
    public async Task<IActionResult> Generate(string feature, [FromBody] AiPromptRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var result = await ai.GenerateAsync(userId, feature, request.Prompt ?? string.Empty, request.Context, cancellationToken);
            return Ok(result);
        }
        catch (AiUnavailableException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails { Status = 503, Title = exception.Message });
        }
        catch (AiLimitException exception)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new ProblemDetails { Status = 429, Title = exception.Message });
        }
    }

    [HttpPost("course-qa")]
    public async Task<IActionResult> CourseQa([FromBody] CourseQaRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Question is required." });

        var result = await courseQa.AnswerAsync(userId, request.Question, request.MaxResults ?? 5, cancellationToken);
        return Ok(new
        {
            answer = result.Answer,
            sources = result.Sources,
            totalMatches = result.TotalMatches
        });
    }

    [HttpGet("admin/usage")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> Usage([FromQuery] int take = 100, CancellationToken cancellationToken = default)
    {
        take = Math.Clamp(take, 1, 500);
        var usage = await dbContext.AiUsageRecords.AsNoTracking()
            .OrderByDescending(u => u.CreatedAtUtc).Take(take)
            .Select(u => new { u.Id, u.UserId, u.Feature, u.Provider, u.TokensIn, u.TokensOut, u.CostUsd, u.Succeeded, u.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var todayStart = new DateTimeOffset(DateTimeOffset.UtcNow.Date, TimeSpan.Zero);
        var today = await dbContext.AiUsageRecords.AsNoTracking().Where(u => u.CreatedAtUtc >= todayStart).ToListAsync(cancellationToken);
        return Ok(new { usage, todayRequests = today.Count, todayCost = today.Sum(u => u.CostUsd) });
    }

    [HttpPut("admin/availability")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> UpdateAvailability([FromBody] Dictionary<string, bool> settings, CancellationToken cancellationToken)
    {
        foreach (var (key, value) in settings)
        {
            var setting = await dbContext.SiteSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
            if (setting is null)
            {
                setting = new SiteSetting { Key = key };
                dbContext.SiteSettings.Add(setting);
            }
            setting.Value = value ? "true" : "false";
            setting.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record AiPromptRequest(string? Prompt, string? Context);

    public sealed record CourseQaRequest(string Question, int? MaxResults);
}