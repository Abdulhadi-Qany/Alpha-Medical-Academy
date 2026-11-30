using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/institutions")]
[Authorize(Policy = "institutions.view")]
public sealed class AdminInstitutionsController(ApplicationDbContext dbContext, OrganizationService organizations) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var list = await organizations.ListAsync(cancellationToken);
        return Ok(list.Select(o => new
        {
            o.Id,
            o.Name,
            type = o.Type.ToString(),
            o.ContactEmail,
            status = o.Status.ToString(),
            o.AllocatedSeats
        }));
    }

    [HttpPost]
    [Authorize(Policy = "institutions.manage")]
    public async Task<IActionResult> Create([FromBody] CreateRequest request, CancellationToken cancellationToken)
    {
        var type = Enum.TryParse<OrganizationType>(request.Type, ignoreCase: true, out var parsed) ? parsed : OrganizationType.Other;
        try
        {
            var organization = await organizations.CreateAsync(new OrganizationInput(request.Name, type, request.ContactEmail, request.AllocatedSeats), cancellationToken);
            return Ok(new { organization.Id });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/courses")]
    [Authorize(Policy = "institutions.manage")]
    public async Task<IActionResult> AddCourse(Guid id, [FromBody] CourseRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await organizations.AddCourseAsync(id, request.CourseId, cancellationToken);
            return Ok(new { id, request.CourseId });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("{id:guid}/members")]
    public async Task<IActionResult> Members(Guid id, CancellationToken cancellationToken)
    {
        var members = await organizations.GetMembersAsync(id, cancellationToken);
        return Ok(members.Select(m => new
        {
            m.Id,
            studentId = m.StudentUserId,
            studentName = (m.Student.FirstName + " " + m.Student.LastName).Trim(),
            studentEmail = m.Student.Email,
            status = m.Status.ToString(),
            m.JoinedAtUtc
        }));
    }

    [HttpPost("{id:guid}/members")]
    [Authorize(Policy = "institutions.manage")]
    public async Task<IActionResult> Allocate(Guid id, [FromBody] MemberRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var member = await organizations.AllocateMemberAsync(id, request.StudentId, cancellationToken);
            return Ok(new { member.Id, member.StudentUserId, status = member.Status.ToString() });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/members/{studentId:guid}/revoke")]
    [Authorize(Policy = "institutions.manage")]
    public async Task<IActionResult> Revoke(Guid id, Guid studentId, CancellationToken cancellationToken)
    {
        try
        {
            await organizations.RevokeMemberAsync(id, studentId, cancellationToken);
            return Ok(new { id, studentId });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("{id:guid}/report")]
    public async Task<IActionResult> Report(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await organizations.GetReportAsync(id, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = exception.Message });
        }
    }

    public sealed record CreateRequest(string Name, string? Type, string? ContactEmail, int? AllocatedSeats);
    public sealed record CourseRequest(Guid CourseId);
    public sealed record MemberRequest(Guid StudentId);
}