using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorCourseController(
    InstructorCourseService courses,
    InstructorProfileService profiles,
    ApplicationDbContext dbContext,
    INotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var items = await courses.GetMyCoursesAsync(profile.Id, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var course = await courses.GetCourseWithDetailsAsync(profile.Id, id, cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }

    [HttpPost]
    [Authorize(Policy = "courses.create")]
    public async Task<IActionResult> Create([FromBody] InstructorCourseInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var course = await courses.CreateCourseAsync(profile.Id, input, cancellationToken);
            return Ok(course);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "courses.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] InstructorCourseInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var course = await courses.UpdateCourseAsync(profile.Id, id, input, cancellationToken);

            var studentIds = await dbContext.Enrollments.AsNoTracking()
                .Where(e => e.CourseId == id
                    && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
                .Select(e => e.StudentUserId).Distinct().ToListAsync(cancellationToken);
            foreach (var studentId in studentIds)
            {
                await notifications.NotifyAsync(studentId, NotificationCategory.CourseUpdate,
                    "Course updated",
                    $"{course.Title} has been updated.",
                    link: $"/courses/{id}", type: "CourseUpdate",
                    dedupeKey: $"course-update:{id}:{DateTimeOffset.UtcNow:yyyyMMddHHmmss}",
                    channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
            }

            return Ok(course);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = "courses.manage")]
    public async Task<IActionResult> SubmitForApproval(Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            await courses.SubmitForApprovalAsync(profile.Id, id, cancellationToken);
            return Ok(new { id });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{courseId:guid}/sections")]
    [Authorize(Policy = "lessons.manage")]
    public async Task<IActionResult> CreateSection(Guid courseId, [FromBody] InstructorSectionInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var section = await courses.CreateSectionAsync(profile.Id, courseId, input, cancellationToken);
            return Ok(section);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPut("sections/{sectionId:guid}")]
    [Authorize(Policy = "lessons.manage")]
    public async Task<IActionResult> UpdateSection(Guid sectionId, [FromBody] InstructorSectionInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var section = await courses.UpdateSectionAsync(profile.Id, sectionId, input, cancellationToken);
            return Ok(section);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{courseId:guid}/sections/{sectionId:guid}/lessons")]
    [Authorize(Policy = "lessons.manage")]
    public async Task<IActionResult> CreateLesson(Guid courseId, Guid sectionId, [FromBody] InstructorLessonInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var lesson = await courses.CreateLessonAsync(profile.Id, sectionId, input, cancellationToken);

            var studentIds = await dbContext.Enrollments.AsNoTracking()
                .Where(e => e.CourseId == courseId
                    && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
                .Select(e => e.StudentUserId).Distinct().ToListAsync(cancellationToken);
            foreach (var studentId in studentIds)
            {
                await notifications.NotifyAsync(studentId, NotificationCategory.NewLesson,
                    "New lesson available",
                    $"{lesson.Title} has been added to the course.",
                    link: $"/courses/{courseId}", type: "NewLesson", dedupeKey: $"lesson:{lesson.Id}",
                    channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
            }

            return Ok(lesson);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPut("lessons/{lessonId:guid}")]
    [Authorize(Policy = "lessons.manage")]
    public async Task<IActionResult> UpdateLesson(Guid lessonId, [FromBody] InstructorLessonInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var lesson = await courses.UpdateLessonAsync(profile.Id, lessonId, input, cancellationToken);
            return Ok(lesson);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("lessons/{lessonId:guid}/resources")]
    [Authorize(Policy = "lessons.manage")]
    public async Task<IActionResult> UploadResource(Guid lessonId, [FromBody] InstructorResourceInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var resource = await courses.UploadResourceAsync(profile.Id, lessonId, input, cancellationToken);
            return Ok(resource);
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