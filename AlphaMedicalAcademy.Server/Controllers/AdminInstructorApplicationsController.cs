using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/instructor-applications")]
[Authorize(Policy = "instructor-applications.view")]
public sealed class AdminInstructorApplicationsController(InstructorApplicationService applications) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] InstructorApplicationStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var filter = new InstructorApplicationListFilter(status, search, page, pageSize);
        var items = await applications.ListAsync(filter, cancellationToken);
        var total = await applications.CountAsync(filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var application = await applications.GetByIdAsync(id, cancellationToken);
        return application is null ? NotFound() : Ok(application);
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = "instructor-applications.manage")]
    public async Task<IActionResult> Review(Guid id, [FromBody] InstructorApplicationReviewInput input, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier), out var reviewerId))
            return Unauthorized();

        try
        {
            var application = await applications.ReviewAsync(id, reviewerId, input, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }
}