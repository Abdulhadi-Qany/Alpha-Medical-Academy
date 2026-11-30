using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/students")]
[Authorize(Policy = "enrollments.view")]
public sealed class InstructorStudentController(InstructorStudentService students, InstructorProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        Guid courseId,
        [FromQuery] EnrollmentStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var filter = new InstructorStudentFilter(status, search, page, pageSize);
        var items = await students.GetEnrolledStudentsAsync(profile.Id, courseId, filter, cancellationToken);
        var total = await students.CountEnrolledStudentsAsync(profile.Id, courseId, filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetAllCoursesSummary(CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var summary = await students.GetAllCourseStudentsSummaryAsync(profile.Id, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("{studentId:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var detail = await students.GetStudentDetailAsync(profile.Id, courseId, studentId, cancellationToken);
        return detail is null ? NotFound() : Ok(detail);
    }

    private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));
        return await profiles.GetByUserIdAsync(userId, cancellationToken);
    }
}