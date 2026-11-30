using System.Security.Claims;
using AlphaMedicalAcademy.Server.Services.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/institutions")]
[Authorize]
public sealed class InstitutionsController(OrganizationService organizations) : ControllerBase
{
    [HttpGet("my")]
    public async Task<IActionResult> My(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var list = await organizations.GetForStudentAsync(userId, cancellationToken);
        return Ok(list.Select(o => new
        {
            o.Id,
            o.Name,
            type = o.Type.ToString(),
            o.ContactEmail,
            o.AllocatedSeats
        }));
    }

    private bool TryGetUserId(out Guid userId)
        => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);
}