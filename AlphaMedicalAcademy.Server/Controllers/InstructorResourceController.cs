using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/resources")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorResourceController(InstructorResourceService resources, InstructorProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var items = await resources.GetByCourseAsync(profile.Id, courseId, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var item = await resources.GetByIdAsync(profile.Id, id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Create(Guid courseId, [FromBody] InstructorResourceInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        if (input.CourseId != courseId) return BadRequest(new ProblemDetails { Status = 400, Title = "Course ID mismatch." });

        try
        {
            var resource = await resources.CreateAsync(profile.Id, input, cancellationToken);
            return Ok(resource);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Update(Guid courseId, Guid id, [FromBody] InstructorResourceInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var resource = await resources.UpdateAsync(profile.Id, id, input, cancellationToken);
            return Ok(resource);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Delete(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            await resources.DeleteAsync(profile.Id, id, cancellationToken);
            return Ok(new { id });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/download")]
    public async Task<IActionResult> RecordDownload(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        await resources.IncrementDownloadCountAsync(id, cancellationToken);
        return Ok();
    }

    private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));
        return await profiles.GetByUserIdAsync(userId, cancellationToken);
    }
}