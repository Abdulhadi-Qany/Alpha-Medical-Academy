using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

public sealed record CurriculumDto(Guid CourseId, IReadOnlyCollection<SectionDto> Sections, IReadOnlyCollection<TopicDto> Topics, IReadOnlyCollection<MilestoneDto> Milestones);
public sealed record SectionDto(Guid Id, string Title, string Description, List<string> LearningObjectives,
    bool IsAvailable, DateTimeOffset? AvailabilityDateUtc, Dictionary<string, object?> CompletionRequirements,
    int Position, IReadOnlyCollection<LessonDto> Lessons, IReadOnlyCollection<TopicDto> Topics);
public sealed record LessonDto(Guid Id, string Title, string Description, string? Content, string? VideoUrl,
    string? ExternalUrl, string? ResourceUrl, string LessonType, bool IsFreePreview, bool IsRequired,
    DateTimeOffset? AvailabilityDateUtc, Guid? PrerequisiteLessonId,
    int DurationMinutes, int Position, IReadOnlyCollection<ResourceDto> Resources,
    AssessmentDto? Assessment);
public sealed record TopicDto(Guid Id, string Title, string? Description, int Position);
public sealed record MilestoneDto(Guid Id, string Title, string? Description, string Type, Guid? RelatedItemId, int Position);
public sealed record ResourceDto(Guid Id, string Title, string? Url, string? FilePath, string? ContentType, long FileSizeBytes);
public sealed record AssessmentDto(Guid Id, string Title, int PassingScorePercent);

public sealed record CreateSectionRequest(Guid CourseId, [Required, StringLength(160)] string Title,
    [StringLength(2000)] string? Description, List<string>? LearningObjectives,
    DateTimeOffset? AvailabilityDateUtc, Dictionary<string, object?>? CompletionRequirements,
    bool IsAvailable = true);
public sealed record UpdateSectionRequest([StringLength(160)] string? Title,
    [StringLength(2000)] string? Description, List<string>? LearningObjectives, bool? IsAvailable,
    DateTimeOffset? AvailabilityDateUtc, Dictionary<string, object?>? CompletionRequirements);

public sealed record CreateLessonRequest(Guid SectionId, [Required, StringLength(180)] string Title,
    [StringLength(2000)] string? Description, string? Content, string? VideoUrl, string? ExternalUrl,
    string? ResourceUrl, [Required] string LessonType, bool IsFreePreview,
    DateTimeOffset? AvailabilityDateUtc, Guid? PrerequisiteLessonId,
    bool IsRequired = true, int DurationMinutes = 0);
public sealed record UpdateLessonRequest([StringLength(180)] string? Title, [StringLength(2000)] string? Description,
    string? Content, string? VideoUrl, string? ExternalUrl, string? ResourceUrl, string? LessonType,
    bool? IsFreePreview, bool? IsRequired, DateTimeOffset? AvailabilityDateUtc, Guid? PrerequisiteLessonId,
    int? DurationMinutes);

public sealed record ReorderSectionsRequest(Guid CourseId, List<Guid> Order);
public sealed record ReorderLessonsRequest(List<Guid> LessonIds);
public sealed record MoveLessonRequest(Guid LessonId, Guid TargetSectionId);
public sealed record CreateTopicRequest(Guid CourseId, Guid? SectionId, [Required, StringLength(160)] string Title, [StringLength(2000)] string? Description);
public sealed record UpdateTopicRequest([StringLength(160)] string? Title, [StringLength(2000)] string? Description, int? Position);
public sealed record CreateMilestoneRequest(Guid CourseId, [Required, StringLength(160)] string Title, [StringLength(2000)] string? Description, [Required] MilestoneType Type, Guid? RelatedItemId, int Position);
public sealed record UpdateMilestoneRequest([StringLength(160)] string? Title, [StringLength(2000)] string? Description, MilestoneType? Type, Guid? RelatedItemId, int? Position);
public sealed record ReorderTopicsRequest(Guid CourseId, Guid? SectionId, List<Guid> Order);
public sealed record ReorderMilestonesRequest(Guid CourseId, List<Guid> Order);

[ApiController]
[Route("api/v1/curriculum")]
[Authorize(Roles = "SuperAdministrator,Administrator,Instructor")]
public sealed class CurriculumController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet("{courseId:guid}")]
    public async Task<IActionResult> GetCurriculum(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Assessment)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Resources)
            .Include(c => c.Instructors)
            .Include(c => c.Topics)
            .Include(c => c.Milestones)
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var sections = await dbContext.CourseSections
            .AsNoTracking()
            .Where(s => s.CourseId == courseId)
            .Include(s => s.Lessons).ThenInclude(l => l.Assessment)
            .Include(s => s.Lessons).ThenInclude(l => l.Resources)
            .Include(s => s.Topics)
            .OrderBy(s => s.Position)
            .ToListAsync(cancellationToken);

        var sectionDtos = sections.Select(s => new SectionDto(
            s.Id, s.Title, s.Description, s.LearningObjectives, s.IsAvailable,
            s.AvailabilityDateUtc, s.CompletionRequirements, s.Position,
            s.Lessons.OrderBy(l => l.Position).Select(l => new LessonDto(
                l.Id, l.Title, l.Description, l.Content, l.VideoUrl, l.ExternalUrl,
                l.ResourceUrl, l.LessonType.ToString(), l.IsFreePreview, l.IsRequired,
                l.AvailabilityDateUtc, l.PrerequisiteLessonId,
                l.DurationMinutes, l.Position,
                l.Resources.Select(r => new ResourceDto(r.Id, r.Title, r.Url, r.FilePath, r.ContentType, r.FileSizeBytes)).ToList(),
                l.Assessment is not null ? new AssessmentDto(l.Assessment.Id, l.Assessment.Title, l.Assessment.PassingScorePercent) : null
            )).ToList(),
            s.Topics.OrderBy(t => t.Position).Select(t => new TopicDto(t.Id, t.Title, t.Description, t.Position)).ToList()
        )).ToList();

        var topics = await dbContext.CourseCurriculumTopics
            .AsNoTracking()
            .Where(t => t.CourseId == courseId && t.SectionId == null)
            .OrderBy(t => t.Position)
            .Select(t => new TopicDto(t.Id, t.Title, t.Description, t.Position))
            .ToListAsync(cancellationToken);

        var milestones = await dbContext.CourseCurriculumMilestones
            .AsNoTracking()
            .Where(m => m.CourseId == courseId)
            .OrderBy(m => m.Position)
            .Select(m => new MilestoneDto(m.Id, m.Title, m.Description, m.Type.ToString(), m.RelatedItemId, m.Position))
            .ToListAsync(cancellationToken);

        return Ok(new CurriculumDto(courseId, sectionDtos, topics, milestones));
    }

    [HttpPost("sections")]
    public async Task<IActionResult> CreateSection(CreateSectionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var maxPos = await dbContext.CourseSections
            .Where(s => s.CourseId == request.CourseId)
            .MaxAsync(s => (int?)s.Position, cancellationToken) ?? 0;

        var section = new CourseSection
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            LearningObjectivesJson = request.LearningObjectives is { Count: > 0 }
                ? System.Text.Json.JsonSerializer.Serialize(request.LearningObjectives)
                : string.Empty,
            IsAvailable = request.IsAvailable,
            AvailabilityDateUtc = request.AvailabilityDateUtc,
            CompletionRequirementsJson = request.CompletionRequirements is { Count: > 0 }
                ? System.Text.Json.JsonSerializer.Serialize(request.CompletionRequirements)
                : string.Empty,
            Position = maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseSections.Add(section);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new SectionDto(section.Id, section.Title, section.Description, section.LearningObjectives,
            section.IsAvailable, section.AvailabilityDateUtc, section.CompletionRequirements, section.Position,
            [], []));
    }

    [HttpPut("sections/{sectionId:guid}")]
    public async Task<IActionResult> UpdateSection(Guid sectionId, UpdateSectionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var section = await dbContext.CourseSections
            .Include(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(s => s.Id == sectionId, cancellationToken);
        if (section is null) return NotFound(new ProblemDetails { Status = 404, Title = "Section not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && section.Course.InstructorUserId != userId && !section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (request.Title != null) section.Title = request.Title.Trim();
        if (request.Description != null) section.Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim();
        if (request.LearningObjectives != null) section.LearningObjectivesJson = request.LearningObjectives.Count > 0
            ? System.Text.Json.JsonSerializer.Serialize(request.LearningObjectives)
            : string.Empty;
        if (request.IsAvailable.HasValue) section.IsAvailable = request.IsAvailable.Value;
        if (request.AvailabilityDateUtc.HasValue) section.AvailabilityDateUtc = request.AvailabilityDateUtc.Value;
        if (request.CompletionRequirements != null) section.CompletionRequirementsJson = request.CompletionRequirements.Count > 0
            ? System.Text.Json.JsonSerializer.Serialize(request.CompletionRequirements)
            : string.Empty;
        section.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new SectionDto(section.Id, section.Title, section.Description, section.LearningObjectives,
            section.IsAvailable, section.AvailabilityDateUtc, section.CompletionRequirements, section.Position,
            [], []));
    }

    [HttpDelete("sections/{sectionId:guid}")]
    public async Task<IActionResult> DeleteSection(Guid sectionId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var section = await dbContext.CourseSections
            .Include(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(s => s.Id == sectionId, cancellationToken);
        if (section is null) return NotFound(new ProblemDetails { Status = 404, Title = "Section not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && section.Course.InstructorUserId != userId && !section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        dbContext.CourseSections.Remove(section);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("lessons")]
    public async Task<IActionResult> CreateLesson(CreateLessonRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var section = await dbContext.CourseSections
            .Include(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(s => s.Id == request.SectionId, cancellationToken);
        if (section is null) return NotFound(new ProblemDetails { Status = 404, Title = "Section not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && section.Course.InstructorUserId != userId && !section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (!Enum.TryParse<LessonType>(request.LessonType, true, out var lessonType))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid lesson type" });

        var maxPos = await dbContext.CourseLessons
            .Where(l => l.SectionId == request.SectionId)
            .MaxAsync(l => (int?)l.Position, cancellationToken) ?? 0;

        var lesson = new CourseLesson
        {
            Id = Guid.NewGuid(),
            SectionId = request.SectionId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            Content = string.IsNullOrWhiteSpace(request.Content) ? null : request.Content.Trim(),
            VideoUrl = string.IsNullOrWhiteSpace(request.VideoUrl) ? null : request.VideoUrl.Trim(),
            ExternalUrl = string.IsNullOrWhiteSpace(request.ExternalUrl) ? null : request.ExternalUrl.Trim(),
            ResourceUrl = string.IsNullOrWhiteSpace(request.ResourceUrl) ? null : request.ResourceUrl.Trim(),
            LessonType = lessonType,
            IsFreePreview = request.IsFreePreview,
            AvailabilityDateUtc = request.AvailabilityDateUtc,
            PrerequisiteLessonId = request.PrerequisiteLessonId,
            IsRequired = request.IsRequired,
            DurationMinutes = request.DurationMinutes,
            Position = maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseLessons.Add(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new LessonDto(lesson.Id, lesson.Title, lesson.Description, lesson.Content, lesson.VideoUrl,
            lesson.ExternalUrl, lesson.ResourceUrl, lesson.LessonType.ToString(), lesson.IsFreePreview, lesson.IsRequired,
            lesson.AvailabilityDateUtc, lesson.PrerequisiteLessonId,
            lesson.DurationMinutes, lesson.Position, [], null));
    }

    [HttpPut("lessons/{lessonId:guid}")]
    public async Task<IActionResult> UpdateLesson(Guid lessonId, UpdateLessonRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (request.Title != null) lesson.Title = request.Title.Trim();
        if (request.Description != null) lesson.Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim();
        if (request.Content != null) lesson.Content = string.IsNullOrWhiteSpace(request.Content) ? null : request.Content.Trim();
        if (request.VideoUrl != null) lesson.VideoUrl = string.IsNullOrWhiteSpace(request.VideoUrl) ? null : request.VideoUrl.Trim();
        if (request.ExternalUrl != null) lesson.ExternalUrl = string.IsNullOrWhiteSpace(request.ExternalUrl) ? null : request.ExternalUrl.Trim();
        if (request.ResourceUrl != null) lesson.ResourceUrl = string.IsNullOrWhiteSpace(request.ResourceUrl) ? null : request.ResourceUrl.Trim();
        if (request.LessonType != null)
        {
            if (!Enum.TryParse<LessonType>(request.LessonType, true, out var lessonType))
                return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid lesson type" });
            lesson.LessonType = lessonType;
        }
        if (request.IsFreePreview.HasValue) lesson.IsFreePreview = request.IsFreePreview.Value;
        if (request.IsRequired.HasValue) lesson.IsRequired = request.IsRequired.Value;
        if (request.AvailabilityDateUtc.HasValue) lesson.AvailabilityDateUtc = request.AvailabilityDateUtc.Value;
        if (request.PrerequisiteLessonId.HasValue) lesson.PrerequisiteLessonId = request.PrerequisiteLessonId.Value;
        if (request.DurationMinutes.HasValue) lesson.DurationMinutes = request.DurationMinutes.Value;
        lesson.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new LessonDto(lesson.Id, lesson.Title, lesson.Description, lesson.Content, lesson.VideoUrl,
            lesson.ExternalUrl, lesson.ResourceUrl, lesson.LessonType.ToString(), lesson.IsFreePreview, lesson.IsRequired,
            lesson.AvailabilityDateUtc, lesson.PrerequisiteLessonId,
            lesson.DurationMinutes, lesson.Position, [], null));
    }

    [HttpDelete("lessons/{lessonId:guid}")]
    public async Task<IActionResult> DeleteLesson(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        dbContext.CourseLessons.Remove(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("sections/reorder")]
    public async Task<IActionResult> ReorderSections(ReorderSectionsRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .Include(c => c.Sections)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var sectionIds = course.Sections.Select(s => s.Id).ToHashSet();
        if (!request.Order.All(id => sectionIds.Contains(id)))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid section IDs provided" });

        var sections = course.Sections.ToList();
        var positionMap = request.Order
            .Select((id, index) => new { Id = id, Position = index + 1 })
            .ToDictionary(x => x.Id, x => x.Position);

        foreach (var section in sections)
        {
            if (positionMap.TryGetValue(section.Id, out var pos))
                section.Position = pos;
            section.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Sections reordered" });
    }

    [HttpPost("lessons/reorder")]
    public async Task<IActionResult> ReorderLessons(ReorderLessonsRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == request.LessonIds.First(), cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var sectionLessonIds = await dbContext.CourseLessons
            .Where(l => l.SectionId == lesson.SectionId)
            .Select(l => l.Id)
            .ToHashSetAsync(cancellationToken);

        if (!request.LessonIds.All(id => sectionLessonIds.Contains(id)))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid lesson IDs provided" });

        var lessons = await dbContext.CourseLessons
            .Where(l => l.SectionId == lesson.SectionId)
            .ToListAsync(cancellationToken);

        var positionMap = request.LessonIds
            .Select((id, index) => new { Id = id, Position = index + 1 })
            .ToDictionary(x => x.Id, x => x.Position);

        foreach (var l in lessons)
        {
            if (positionMap.TryGetValue(l.Id, out var pos))
                l.Position = pos;
            l.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Lessons reordered" });
    }

    [HttpPost("lessons/move")]
    public async Task<IActionResult> MoveLesson(MoveLessonRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var targetSection = await dbContext.CourseSections
            .Include(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(s => s.Id == request.TargetSectionId, cancellationToken);
        if (targetSection is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target section not found" });

        if (targetSection.CourseId != lesson.Section.CourseId)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Target section must belong to the same course" });

        var isAdminTarget = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdminTarget && targetSection.Course.InstructorUserId != userId && !targetSection.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var maxPos = await dbContext.CourseLessons
            .Where(l => l.SectionId == request.TargetSectionId)
            .MaxAsync(l => (int?)l.Position, cancellationToken) ?? 0;

        lesson.SectionId = request.TargetSectionId;
        lesson.Position = maxPos + 1;
        lesson.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Lesson moved" });
    }

    [HttpGet("{courseId:guid}/warnings")]
    public async Task<IActionResult> GetCurriculumWarnings(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Assessment)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Resources)
            .Include(c => c.Topics)
            .Include(c => c.Milestones)
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var warnings = new List<string>();

        if (!course.Sections.Any())
        {
            warnings.Add("Course has no sections.");
        }
        else
        {
            foreach (var section in course.Sections.OrderBy(s => s.Position))
            {
                if (string.IsNullOrWhiteSpace(section.Title))
                    warnings.Add($"Section {section.Position} is missing a title.");

                if (!section.Lessons.Any())
                {
                    warnings.Add($"Section '{section.Title}' has no lessons.");
                }
                else
                {
                    foreach (var lesson in section.Lessons.OrderBy(l => l.Position))
                    {
                        if (string.IsNullOrWhiteSpace(lesson.Title))
                            warnings.Add($"Lesson in section '{section.Title}' is missing a title.");

                        if (lesson.LessonType == LessonType.VideoLecture && string.IsNullOrWhiteSpace(lesson.VideoUrl))
                            warnings.Add($"Video lecture '{lesson.Title}' in section '{section.Title}' is missing a video URL.");

                        if (lesson.LessonType == LessonType.ExternalLink && string.IsNullOrWhiteSpace(lesson.ExternalUrl))
                            warnings.Add($"External link '{lesson.Title}' in section '{section.Title}' is missing a URL.");

                        if (lesson.LessonType == LessonType.PdfResource && string.IsNullOrWhiteSpace(lesson.ResourceUrl))
                            warnings.Add($"PDF resource '{lesson.Title}' in section '{section.Title}' is missing a resource URL.");

                        if (lesson.LessonType == LessonType.Presentation && string.IsNullOrWhiteSpace(lesson.ResourceUrl) && string.IsNullOrWhiteSpace(lesson.ExternalUrl))
                            warnings.Add($"Presentation '{lesson.Title}' in section '{section.Title}' is missing a resource or external URL.");

                        if (lesson.LessonType == LessonType.Quiz && lesson.Assessment == null)
                            warnings.Add($"Quiz '{lesson.Title}' in section '{section.Title}' has no assessment configured.");

                        if (lesson.DurationMinutes <= 0)
                            warnings.Add($"Lesson '{lesson.Title}' in section '{section.Title}' has zero or negative duration.");

                        if (lesson.PrerequisiteLessonId.HasValue)
                        {
                            var prereq = course.Sections.SelectMany(s => s.Lessons).FirstOrDefault(l => l.Id == lesson.PrerequisiteLessonId.Value);
                            if (prereq == null)
                                warnings.Add($"Lesson '{lesson.Title}' references a non-existent prerequisite lesson.");
                        }
                    }

                    var hasCircular = CheckCircularPrerequisites(section.Lessons.ToList());
                    if (hasCircular)
                        warnings.Add($"Section '{section.Title}' has circular lesson prerequisites.");
                }

                if (section.Topics.Any() && string.IsNullOrWhiteSpace(section.Title))
                    warnings.Add($"Section at position {section.Position} has topics but no title.");
            }

            var allLessons = course.Sections.SelectMany(s => s.Lessons).ToList();
            var crossSectionCircular = CheckCircularPrerequisites(allLessons);
            if (crossSectionCircular)
                warnings.Add("Course has circular lesson prerequisites across sections.");

            if (!course.Milestones.Any())
            {
                warnings.Add("Course has no learning milestones defined.");
            }
            else
            {
                foreach (var milestone in course.Milestones.OrderBy(m => m.Position))
                {
                    if (string.IsNullOrWhiteSpace(milestone.Title))
                        warnings.Add($"Milestone at position {milestone.Position} is missing a title.");
                }
            }
        }

        return Ok(new { warnings });
    }

    [HttpPost("topics")]
    public async Task<IActionResult> CreateTopic(CreateTopicRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (request.SectionId.HasValue)
        {
            var section = await dbContext.CourseSections.FirstOrDefaultAsync(s => s.Id == request.SectionId.Value && s.CourseId == request.CourseId, cancellationToken);
            if (section is null) return NotFound(new ProblemDetails { Status = 404, Title = "Section not found" });
        }

        var maxPos = await dbContext.CourseCurriculumTopics
            .Where(t => t.CourseId == request.CourseId && t.SectionId == request.SectionId)
            .MaxAsync(t => (int?)t.Position, cancellationToken) ?? 0;

        var topic = new CourseCurriculumTopic
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            SectionId = request.SectionId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            Position = maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseCurriculumTopics.Add(topic);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new TopicDto(topic.Id, topic.Title, topic.Description, topic.Position));
    }

    [HttpPut("topics/{topicId:guid}")]
    public async Task<IActionResult> UpdateTopic(Guid topicId, UpdateTopicRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var topic = await dbContext.CourseCurriculumTopics
            .Include(t => t.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);
        if (topic is null) return NotFound(new ProblemDetails { Status = 404, Title = "Topic not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && topic.Course.InstructorUserId != userId && !topic.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (request.Title != null) topic.Title = request.Title.Trim();
        if (request.Description != null) topic.Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim();
        if (request.Position.HasValue) topic.Position = request.Position.Value;
        topic.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new TopicDto(topic.Id, topic.Title, topic.Description, topic.Position));
    }

    [HttpDelete("topics/{topicId:guid}")]
    public async Task<IActionResult> DeleteTopic(Guid topicId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var topic = await dbContext.CourseCurriculumTopics
            .Include(t => t.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken);
        if (topic is null) return NotFound(new ProblemDetails { Status = 404, Title = "Topic not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && topic.Course.InstructorUserId != userId && !topic.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        dbContext.CourseCurriculumTopics.Remove(topic);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("topics/reorder")]
    public async Task<IActionResult> ReorderTopics(ReorderTopicsRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var topics = await dbContext.CourseCurriculumTopics
            .Where(t => t.CourseId == request.CourseId && t.SectionId == request.SectionId)
            .ToListAsync(cancellationToken);

        var positionMap = request.Order
            .Select((id, index) => new { Id = id, Position = index + 1 })
            .ToDictionary(x => x.Id, x => x.Position);

        foreach (var topic in topics)
        {
            if (positionMap.TryGetValue(topic.Id, out var pos))
                topic.Position = pos;
            topic.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Topics reordered" });
    }

    [HttpPost("milestones")]
    public async Task<IActionResult> CreateMilestone(CreateMilestoneRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var maxPos = await dbContext.CourseCurriculumMilestones
            .Where(m => m.CourseId == request.CourseId)
            .MaxAsync(m => (int?)m.Position, cancellationToken) ?? 0;

        var milestone = new CourseCurriculumMilestone
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            Type = request.Type,
            RelatedItemId = request.RelatedItemId,
            Position = request.Position > 0 ? request.Position : maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseCurriculumMilestones.Add(milestone);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new MilestoneDto(milestone.Id, milestone.Title, milestone.Description, milestone.Type.ToString(), milestone.RelatedItemId, milestone.Position));
    }

    [HttpPut("milestones/{milestoneId:guid}")]
    public async Task<IActionResult> UpdateMilestone(Guid milestoneId, UpdateMilestoneRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var milestone = await dbContext.CourseCurriculumMilestones
            .Include(m => m.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(m => m.Id == milestoneId, cancellationToken);
        if (milestone is null) return NotFound(new ProblemDetails { Status = 404, Title = "Milestone not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && milestone.Course.InstructorUserId != userId && !milestone.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (request.Title != null) milestone.Title = request.Title.Trim();
        if (request.Description != null) milestone.Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim();
        if (request.Type.HasValue) milestone.Type = request.Type.Value;
        if (request.RelatedItemId.HasValue) milestone.RelatedItemId = request.RelatedItemId.Value;
        if (request.Position.HasValue) milestone.Position = request.Position.Value;
        milestone.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new MilestoneDto(milestone.Id, milestone.Title, milestone.Description, milestone.Type.ToString(), milestone.RelatedItemId, milestone.Position));
    }

    [HttpDelete("milestones/{milestoneId:guid}")]
    public async Task<IActionResult> DeleteMilestone(Guid milestoneId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var milestone = await dbContext.CourseCurriculumMilestones
            .Include(m => m.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(m => m.Id == milestoneId, cancellationToken);
        if (milestone is null) return NotFound(new ProblemDetails { Status = 404, Title = "Milestone not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && milestone.Course.InstructorUserId != userId && !milestone.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        dbContext.CourseCurriculumMilestones.Remove(milestone);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("milestones/reorder")]
    public async Task<IActionResult> ReorderMilestones(ReorderMilestonesRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var milestones = await dbContext.CourseCurriculumMilestones
            .Where(m => m.CourseId == request.CourseId)
            .ToListAsync(cancellationToken);

        var positionMap = request.Order
            .Select((id, index) => new { Id = id, Position = index + 1 })
            .ToDictionary(x => x.Id, x => x.Position);

        foreach (var milestone in milestones)
        {
            if (positionMap.TryGetValue(milestone.Id, out var pos))
                milestone.Position = pos;
            milestone.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Milestones reordered" });
    }

    [HttpPost("sections/atomic-reorder")]
    public async Task<IActionResult> AtomicReorderSections(ReorderSectionsRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var sectionIds = course.Sections.Select(s => s.Id).ToHashSet();
        if (!request.Order.All(id => sectionIds.Contains(id)))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid section IDs provided" });

        var affectedEnrollments = await dbContext.Enrollments
            .Where(e => e.CourseId == request.CourseId && e.Status != EnrollmentStatus.NotStarted)
            .CountAsync(cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var sections = course.Sections.ToList();
            var positionMap = request.Order
                .Select((id, index) => new { Id = id, Position = index + 1 })
                .ToDictionary(x => x.Id, x => x.Position);

            foreach (var section in sections)
            {
                if (positionMap.TryGetValue(section.Id, out var pos))
                    section.Position = pos;
                section.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(new { message = "Sections reordered atomically", affectedEnrollments });
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    [HttpPost("lessons/atomic-reorder")]
    public async Task<IActionResult> AtomicReorderLessons(ReorderLessonsRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == request.LessonIds.First(), cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var sectionLessonIds = await dbContext.CourseLessons
            .Where(l => l.SectionId == lesson.SectionId)
            .Select(l => l.Id)
            .ToHashSetAsync(cancellationToken);

        if (!request.LessonIds.All(id => sectionLessonIds.Contains(id)))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid lesson IDs provided" });

        var affectedEnrollments = await dbContext.Enrollments
            .Where(e => e.CourseId == lesson.Section.CourseId && e.Status != EnrollmentStatus.NotStarted)
            .CountAsync(cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var lessons = await dbContext.CourseLessons
                .Where(l => l.SectionId == lesson.SectionId)
                .ToListAsync(cancellationToken);

            var positionMap = request.LessonIds
                .Select((id, index) => new { Id = id, Position = index + 1 })
                .ToDictionary(x => x.Id, x => x.Position);

            foreach (var l in lessons)
            {
                if (positionMap.TryGetValue(l.Id, out var pos))
                    l.Position = pos;
                l.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(new { message = "Lessons reordered atomically", affectedEnrollments });
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private bool CheckCircularPrerequisites(List<CourseLesson> lessons)
    {
        var lessonMap = lessons.ToDictionary(l => l.Id, l => l);
        var visited = new HashSet<Guid>();
        var recursionStack = new HashSet<Guid>();

        foreach (var lesson in lessons)
        {
            if (HasCycle(lesson.Id, lessonMap, visited, recursionStack))
                return true;
        }
        return false;
    }

    private bool HasCycle(Guid lessonId, Dictionary<Guid, CourseLesson> lessonMap, HashSet<Guid> visited, HashSet<Guid> recursionStack)
    {
        if (recursionStack.Contains(lessonId)) return true;
        if (visited.Contains(lessonId)) return false;

        visited.Add(lessonId);
        recursionStack.Add(lessonId);

        if (lessonMap.TryGetValue(lessonId, out var lesson) && lesson.PrerequisiteLessonId.HasValue)
        {
            if (HasCycle(lesson.PrerequisiteLessonId.Value, lessonMap, visited, recursionStack))
                return true;
        }

        recursionStack.Remove(lessonId);
        return false;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);
}