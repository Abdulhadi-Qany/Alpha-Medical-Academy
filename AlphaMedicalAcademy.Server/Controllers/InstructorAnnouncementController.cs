using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/announcements")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorAnnouncementController(
    AnnouncementService announcements,
    InstructorProfileService profiles,
    ApplicationDbContext dbContext,
    INotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var items = await announcements.GetByCourseAsync(profile.Id, courseId, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var item = await announcements.GetByIdAsync(profile.Id, id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Policy = "instructors.manage")]
    [EnableRateLimiting("announcements")]
    public async Task<IActionResult> Create(Guid courseId, [FromBody] InstructorAnnouncementInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        if (input.CourseId != courseId) return BadRequest(new ProblemDetails { Status = 400, Title = "Course ID mismatch." });

        try
        {
            var announcement = await announcements.CreateAsync(profile.Id, input, cancellationToken);

            var studentIds = await dbContext.Enrollments.AsNoTracking()
                .Where(e => e.CourseId == courseId
                    && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
                .Select(e => e.StudentUserId).Distinct().ToListAsync(cancellationToken);
            foreach (var studentId in studentIds)
            {
                await notifications.NotifyAsync(studentId, NotificationCategory.Announcement,
                    input.Title,
                    "A new announcement has been posted for your course.",
                    link: $"/courses/{courseId}", type: "Announcement", dedupeKey: $"announcement:{announcement.Id}",
                    channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
            }

            return Ok(announcement);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Update(Guid courseId, Guid id, [FromBody] InstructorAnnouncementInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var announcement = await announcements.UpdateAsync(profile.Id, id, input, cancellationToken);
            return Ok(announcement);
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
            await announcements.DeleteAsync(profile.Id, id, cancellationToken);
            return Ok(new { id });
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