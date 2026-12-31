using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/catalog/courses/{courseId:guid}/sections")]
[Authorize(Policy = PermissionCatalog.CoursesManage)]
public sealed class AdminCourseContentController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetSections(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await FindManageableCourseAsync(courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var sections = await dbContext.CourseSections.AsNoTracking()
            .Where(section => section.CourseId == courseId)
            .OrderBy(section => section.Position)
            .Select(section => new SectionResponse(section.Id, section.Title, section.Description, section.Position,
                section.Lessons.OrderBy(lesson => lesson.Position)
                    .Select(lesson => new LessonResponse(lesson.Id, lesson.Title, lesson.Description, lesson.Content,
                        lesson.VideoUrl, lesson.DurationMinutes, lesson.Position)).ToArray()))
            .ToListAsync(cancellationToken);
        return Ok(sections);
    }

    [HttpPost]
    public async Task<IActionResult> CreateSection(Guid courseId, SectionRequest request, CancellationToken cancellationToken)
    {
        var course = await FindManageableCourseAsync(courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();
        if (!CanEditContent(course)) return CourseContentLocked();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var position = (await dbContext.CourseSections.Where(section => section.CourseId == courseId)
            .MaxAsync(section => (int?)section.Position, cancellationToken) ?? -1) + 1;
        var section = new CourseSection
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Position = position
        };
        dbContext.CourseSections.Add(section);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetSections), new { courseId },
            new SectionResponse(section.Id, section.Title, section.Description, section.Position, []));
    }

    [HttpPut("{sectionId:guid}")]
    public async Task<IActionResult> UpdateSection(Guid courseId, Guid sectionId, SectionRequest request, CancellationToken cancellationToken)
    {
        var section = await dbContext.CourseSections.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == sectionId && item.CourseId == courseId, cancellationToken);
        if (section is null) return NotFound();
        if (!CanManageCourse(section.Course)) return Forbid();
        if (!CanEditContent(section.Course)) return CourseContentLocked();

        section.Title = request.Title.Trim();
        section.Description = request.Description.Trim();
        section.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new SectionResponse(section.Id, section.Title, section.Description, section.Position, []));
    }

    [HttpDelete("{sectionId:guid}")]
    public async Task<IActionResult> DeleteSection(Guid courseId, Guid sectionId, CancellationToken cancellationToken)
    {
        var section = await dbContext.CourseSections.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == sectionId && item.CourseId == courseId, cancellationToken);
        if (section is null) return NotFound();
        if (!CanManageCourse(section.Course)) return Forbid();
        if (!CanEditContent(section.Course)) return CourseContentLocked();
        if (await dbContext.AssessmentAttempts.AnyAsync(attempt => attempt.Assessment.Lesson.SectionId == sectionId, cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A section with submitted assessment attempts cannot be deleted." });

        dbContext.CourseSections.Remove(section);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{sectionId:guid}/lessons")]
    public async Task<IActionResult> CreateLesson(Guid courseId, Guid sectionId, LessonRequest request, CancellationToken cancellationToken)
    {
        var section = await dbContext.CourseSections.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == sectionId && item.CourseId == courseId, cancellationToken);
        if (section is null) return NotFound();
        if (!CanManageCourse(section.Course)) return Forbid();
        if (!CanEditContent(section.Course)) return CourseContentLocked();
        if (!IsSafeHttpUrl(request.VideoUrl))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "VideoUrl must use HTTP or HTTPS." });

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var position = (await dbContext.CourseLessons.Where(lesson => lesson.SectionId == sectionId)
            .MaxAsync(lesson => (int?)lesson.Position, cancellationToken) ?? -1) + 1;
        var lesson = new CourseLesson
        {
            Id = Guid.NewGuid(),
            SectionId = sectionId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Content = NormalizeOptional(request.Content),
            VideoUrl = NormalizeOptional(request.VideoUrl),
            DurationMinutes = request.DurationMinutes,
            Position = position
        };
        dbContext.CourseLessons.Add(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetSections), new { courseId }, ToLessonResponse(lesson));
    }

    [HttpPut("{sectionId:guid}/lessons/{lessonId:guid}")]
    public async Task<IActionResult> UpdateLesson(Guid courseId, Guid sectionId, Guid lessonId, LessonRequest request, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId, cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (!CanEditContent(lesson.Section.Course)) return CourseContentLocked();
        if (!IsSafeHttpUrl(request.VideoUrl))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "VideoUrl must use HTTP or HTTPS." });

        lesson.Title = request.Title.Trim();
        lesson.Description = request.Description.Trim();
        lesson.Content = NormalizeOptional(request.Content);
        lesson.VideoUrl = NormalizeOptional(request.VideoUrl);
        lesson.DurationMinutes = request.DurationMinutes;
        lesson.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToLessonResponse(lesson));
    }

    [HttpDelete("{sectionId:guid}/lessons/{lessonId:guid}")]
    public async Task<IActionResult> DeleteLesson(Guid courseId, Guid sectionId, Guid lessonId, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId, cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (!CanEditContent(lesson.Section.Course)) return CourseContentLocked();
        if (await dbContext.AssessmentAttempts.AnyAsync(attempt => attempt.Assessment.LessonId == lessonId, cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A lesson with submitted assessment attempts cannot be deleted." });

        dbContext.CourseLessons.Remove(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private Task<Course?> FindManageableCourseAsync(Guid courseId, CancellationToken cancellationToken) =>
        dbContext.Courses.SingleOrDefaultAsync(course => course.Id == courseId, cancellationToken);

    private bool CanManageCourse(Course course) =>
        User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)
        || (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId)
            && course.InstructorUserId == userId);

    private static bool CanEditContent(Course course) => !course.IsEditLocked && course.Status is not (CourseStatus.Published or CourseStatus.Archived);

    private ConflictObjectResult CourseContentLocked() => Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Course content can only be changed while the course is a draft or has been rejected for revision."
    });

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsSafeHttpUrl(string? value) => string.IsNullOrWhiteSpace(value)
        || (Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));

    private static LessonResponse ToLessonResponse(CourseLesson lesson) =>
        new(lesson.Id, lesson.Title, lesson.Description, lesson.Content, lesson.VideoUrl, lesson.DurationMinutes, lesson.Position);

    public sealed record SectionRequest(
        [Required, StringLength(160, MinimumLength = 2)] string Title,
        [StringLength(2000)] string Description);

    public sealed record LessonRequest(
        [Required, StringLength(180, MinimumLength = 2)] string Title,
        [StringLength(2000)] string Description,
        [StringLength(20000)] string? Content,
        [Url, StringLength(2048)] string? VideoUrl,
        [Range(1, 600)] int DurationMinutes);

    public sealed record SectionResponse(Guid Id, string Title, string Description, int Position,
        IReadOnlyCollection<LessonResponse> Lessons);

    public sealed record LessonResponse(Guid Id, string Title, string Description, string? Content,
        string? VideoUrl, int DurationMinutes, int Position);
}
