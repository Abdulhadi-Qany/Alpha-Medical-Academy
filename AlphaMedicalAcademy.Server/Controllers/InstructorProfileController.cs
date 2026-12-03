using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/profile")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorProfileController(InstructorProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet("public/{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublic(string slug, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetBySlugAsync(slug, cancellationToken);
        return profile is null || !profile.IsPublished ? NotFound() : Ok(profile);
    }

    [HttpPut]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Update([FromBody] InstructorProfileInput input, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));
        input = input with { UserId = userId };

        try
        {
            var profile = await profiles.UpdateProfileAsync(userId, input, cancellationToken);
            return Ok(profile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }
}

[ApiController]
[Route("api/v1/admin/instructors")]
[Authorize(Policy = "instructors.view")]
public sealed class AdminInstructorProfileController(InstructorProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] InstructorStatus? status,
        [FromQuery] string? department,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var filter = new InstructorProfileFilter(status, department, search, page, pageSize);
        var items = await profiles.ListAsync(filter, cancellationToken);
        var total = await profiles.CountAsync(filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetByIdAsync(id, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPost("{instructorProfileId:guid}/courses")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AssignCourse(Guid instructorProfileId, [FromBody] InstructorCourseAssignmentInput input, CancellationToken cancellationToken)
    {
        var adminUserId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));

        try
        {
            await profiles.AssignCourseAsync(adminUserId, input, cancellationToken);
            return Ok(new { instructorProfileId, input.CourseId });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpDelete("{instructorProfileId:guid}/courses/{courseId:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RemoveCourse(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await profiles.RemoveCourseAssignmentAsync(instructorProfileId, courseId, cancellationToken);
        return Ok(new { instructorProfileId, courseId });
    }

    [HttpGet("courses/{courseId:guid}/assignments")]
    public async Task<IActionResult> GetCourseAssignments(Guid courseId, CancellationToken cancellationToken)
    {
        var assignments = await profiles.GetCourseAssignmentsAsync(courseId, cancellationToken);
        return Ok(assignments);
    }
}