using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/scholarships")]
[Authorize]
public sealed class ScholarshipsController(ScholarshipService scholarships) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var open = await scholarships.ListOpenAsync(cancellationToken);
        return Ok(open.Select(s => new
        {
            s.Id,
            s.Name,
            s.Description,
            type = s.Type.ToString(),
            s.CoveragePercent,
            s.Currency,
            s.DurationMonths,
            s.StartsAtUtc,
            s.EndsAtUtc,
            eligibilityCriteria = ParseList(s.EligibilityCriteriaJson),
            courses = s.Courses.Select(c => new { c.CourseId })
        }));
    }

    [HttpGet("my")]
    public async Task<IActionResult> My(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var applications = await scholarships.GetForStudentAsync(userId, cancellationToken);
        return Ok(applications.Select(a => new
        {
            a.Id,
            scholarshipId = a.ScholarshipId,
            scholarshipName = a.Scholarship.Name,
            status = a.Status.ToString(),
            a.Statement,
            a.SupportingDocumentsJson,
            a.EligibilityAnswersJson,
            a.AwardedPercent,
            a.DecisionNotes,
            a.ReviewedAtUtc,
            a.CreatedAtUtc
        }));
    }

    [HttpPost("{id:guid}/apply")]
    public async Task<IActionResult> Apply(Guid id, [FromBody] ApplyRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var application = await scholarships.ApplyAsync(userId, id, new ScholarshipApplicationInput(
                request.Statement ?? string.Empty, request.SupportingDocumentsJson, request.EligibilityAnswersJson), cancellationToken);
            return Ok(new { application.Id, status = application.Status.ToString() });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("applications/{id:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            await scholarships.WithdrawAsync(userId, id, cancellationToken);
            return Ok(new { id });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private bool TryGetUserId(out Guid userId)
        => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static IReadOnlyList<string> ParseList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string>();
        try { return System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>(); }
        catch (System.Text.Json.JsonException) { return Array.Empty<string>(); }
    }

    public sealed record ApplyRequest(string? Statement, string? SupportingDocumentsJson, string? EligibilityAnswersJson);
}