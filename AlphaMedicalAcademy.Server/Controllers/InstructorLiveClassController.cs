using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/live-classes")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorLiveClassController(
    LiveClassService liveClasses,
    InstructorProfileService profiles,
    ApplicationDbContext dbContext,
    INotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var items = await liveClasses.GetByCourseAsync(profile.Id, courseId, cancellationToken);
        return Ok(items);
    }

    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming(CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var items = await liveClasses.GetUpcomingAsync(profile.Id, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var item = await liveClasses.GetByIdAsync(profile.Id, id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpGet("{id:guid}/attendees")]
    public async Task<IActionResult> GetAttendees(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var attendees = await liveClasses.GetAttendeesAsync(profile.Id, id, cancellationToken);
        return Ok(attendees);
    }

    [HttpGet("{id:guid}/registrations")]
    public async Task<IActionResult> GetRegistrations(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var registrations = await liveClasses.GetRegistrationsAsync(profile.Id, id, cancellationToken);
            return Ok(registrations);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Create(Guid courseId, [FromBody] InstructorLiveClassInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        if (input.CourseId != courseId) return BadRequest(new ProblemDetails { Status = 400, Title = "Course ID mismatch." });

        try
        {
            var liveClass = await liveClasses.CreateAsync(profile.Id, input, cancellationToken);

            var studentIds = await dbContext.Enrollments.AsNoTracking()
                .Where(e => e.CourseId == courseId
                    && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
                .Select(e => e.StudentUserId).Distinct().ToListAsync(cancellationToken);
            foreach (var studentId in studentIds)
            {
                await notifications.NotifyAsync(studentId, NotificationCategory.LiveClass,
                    "Live class scheduled",
                    $"{input.Title} has been scheduled. Check the course for details.",
                    link: $"/courses/{courseId}", type: "LiveClass", dedupeKey: $"live:{liveClass.Id}",
                    channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
            }

            return Ok(liveClass);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Update(Guid courseId, Guid id, [FromBody] InstructorLiveClassInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var liveClass = await liveClasses.UpdateAsync(profile.Id, id, input, cancellationToken);
            return Ok(liveClass);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/start")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Start(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var liveClass = await liveClasses.StartAsync(profile.Id, id, cancellationToken);
            return Ok(liveClass);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/end")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> End(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var liveClass = await liveClasses.EndAsync(profile.Id, id, cancellationToken);
            return Ok(liveClass);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Cancel(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var liveClass = await liveClasses.CancelAsync(profile.Id, id, cancellationToken);
            return Ok(liveClass);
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
            await liveClasses.DeleteAsync(profile.Id, id, cancellationToken);
            return Ok(new { id });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/reschedule")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Reschedule(Guid courseId, Guid id, [FromBody] RescheduleLiveClassRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var liveClass = await liveClasses.RescheduleAsync(profile.Id, id, request.NewStartUtc, cancellationToken);
            return Ok(liveClass);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/recordings")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddRecording(Guid courseId, Guid id, [FromBody] AddRecordingRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var recording = await liveClasses.AddRecordingAsync(profile.Id, id, request.Url, request.Password, request.DurationSeconds, cancellationToken);
            return Ok(recording);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("{id:guid}/recordings")]
    public async Task<IActionResult> GetRecordings(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var recordings = await liveClasses.GetRecordingsAsync(profile.Id, id, cancellationToken);
            return Ok(recordings);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));
        return await profiles.GetByUserIdAsync(userId, cancellationToken);
    }
}

[ApiController]
[Route("api/v1/instructor/live-classes")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorLiveClassDashboardController(
    LiveClassService liveClasses,
    InstructorProfileService profiles) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
    {
        var profile = await GetProfile(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        return Ok(await liveClasses.GetInstructorDashboardAsync(profile.Id, cancellationToken));
    }

    [HttpGet("{id:guid}/analytics")]
    public async Task<IActionResult> Analytics(Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetProfile(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        try
        {
            return Ok(await liveClasses.GetClassAnalyticsAsync(profile.Id, id, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private async Task<InstructorProfile?> GetProfile(CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawUserId, out var userId)) return null;
        return await profiles.GetByUserIdAsync(userId, cancellationToken);
    }
}

public sealed record RescheduleLiveClassRequest(DateTimeOffset NewStartUtc);
public sealed record AddRecordingRequest(string? Url, string? Password, int DurationSeconds);