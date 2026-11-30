using System.Security.Claims;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/live-classes")]
[Authorize]
public sealed class LiveClassesController(LiveClassService liveClasses) : ControllerBase
{
    [HttpGet("upcoming")]
    public async Task<IActionResult> Upcoming(CancellationToken cancellationToken)
    {
        var studentId = GetUserId();
        if (studentId is null) return Unauthorized();
        var items = await liveClasses.GetUpcomingForStudentAsync(studentId.Value, cancellationToken);
        return Ok(items);
    }

    [HttpGet("attendance/history")]
    public async Task<IActionResult> AttendanceHistory(CancellationToken cancellationToken)
    {
        var studentId = GetUserId();
        if (studentId is null) return Unauthorized();
        var items = await liveClasses.GetAttendanceHistoryAsync(studentId.Value, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var studentId = GetUserId();
        if (studentId is null) return Unauthorized();
        var item = await liveClasses.GetDetailForStudentAsync(studentId.Value, id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("{id:guid}/register")]
    public async Task<IActionResult> Register(Guid id, CancellationToken cancellationToken)
    {
        var studentId = GetUserId();
        if (studentId is null) return Unauthorized();
        try
        {
            await liveClasses.RegisterAsync(studentId.Value, id, cancellationToken);
            return Ok(new { id });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/join")]
    public async Task<IActionResult> Join(Guid id, CancellationToken cancellationToken)
    {
        var studentId = GetUserId();
        if (studentId is null) return Unauthorized();
        try
        {
            var attendee = await liveClasses.JoinAsync(studentId.Value, id, cancellationToken);
            return Ok(attendee);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id, CancellationToken cancellationToken)
    {
        var studentId = GetUserId();
        if (studentId is null) return Unauthorized();
        await liveClasses.LeaveAsync(studentId.Value, id, cancellationToken);
        return Ok(new { id });
    }

    [HttpGet("{id:guid}/recordings")]
    public async Task<IActionResult> Recordings(Guid id, CancellationToken cancellationToken)
    {
        var studentId = GetUserId();
        if (studentId is null) return Unauthorized();
        try
        {
            var recordings = await liveClasses.GetRecordingsForStudentAsync(studentId.Value, id, cancellationToken);
            return Ok(recordings);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}