using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/dashboard")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorDashboardController(InstructorDashboardService dashboard, InstructorProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "The start date must not be after the end date." });
        }

        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var data = await dashboard.GetDashboardAsync(profile.Id, from, to, cancellationToken);
        return Ok(data);
    }

    private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync(CancellationToken cancellationToken)
    {
        var claimValue = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claimValue, out var userId)) return null;
        return await profiles.GetByUserIdAsync(userId, cancellationToken);
    }
}