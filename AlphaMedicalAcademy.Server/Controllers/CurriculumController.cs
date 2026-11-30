using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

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
            )).ToList()
        )).ToList();

        return Ok(new CurriculumDto(courseId, sectionDtos));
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
            LearningObjectivesJson = request.LearningObjectives != null ? JsonSerializer.Serialize(request.LearningObjectives) : null,
            IsAvailable = request.IsAvailable,
            AvailabilityDateUtc = request.AvailabilityDateUtc,
            CompletionRequirementsJson = request.CompletionRequirements != null ? JsonSerializer.Serialize(request.CompletionRequirements) : null,
            Position = maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseSections.Add(section);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetCurriculum), new { courseId = request.CourseId },
            new SectionDto(section.Id, section.Title, section.Description, section.LearningObjectives,
                section.IsAvailable, section.AvailabilityDateUtc, section.CompletionRequirements,
                section.Position, new List<LessonDto>()));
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
        if (request.Description != null) section.Description = request.Description.Trim();
        if (request.LearningObjectives != null) section.LearningObjectivesJson = JsonSerializer.Serialize(request.LearningObjectives);
        if (request.IsAvailable.HasValue) section.IsAvailable = request.IsAvailable.Value;
        if (request.AvailabilityDateUtc.HasValue) section.AvailabilityDateUtc = request.AvailabilityDateUtc.Value;
        if (request.CompletionRequirements != null) section.CompletionRequirementsJson = JsonSerializer.Serialize(request.CompletionRequirements);
        section.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new SectionDto(section.Id, section.Title, section.Description, section.LearningObjectives,
            section.IsAvailable, section.AvailabilityDateUtc, section.CompletionRequirements,
            section.Position, new List<LessonDto>()));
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

    [HttpPost("sections/{sectionId:guid}/duplicate")]
    public async Task<IActionResult> DuplicateSection(Guid sectionId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var section = await dbContext.CourseSections
            .Include(s => s.Course).ThenInclude(c => c.Instructors)
            .Include(s => s.Lessons).ThenInclude(l => l.Resources)
            .FirstOrDefaultAsync(s => s.Id == sectionId, cancellationToken);
        if (section is null) return NotFound(new ProblemDetails { Status = 404, Title = "Section not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && section.Course.InstructorUserId != userId && !section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var maxPos = await dbContext.CourseSections
            .Where(s => s.CourseId == section.CourseId)
            .MaxAsync(s => (int?)s.Position, cancellationToken) ?? 0;

        var newSection = new CourseSection
        {
            Id = Guid.NewGuid(),
            CourseId = section.CourseId,
            Title = $"{section.Title} (Copy)",
            Description = section.Description,
            LearningObjectivesJson = section.LearningObjectivesJson,
            IsAvailable = section.IsAvailable,
            AvailabilityDateUtc = section.AvailabilityDateUtc,
            CompletionRequirementsJson = section.CompletionRequirementsJson,
            Position = maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseSections.Add(newSection);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var lesson in section.Lessons.OrderBy(l => l.Position))
        {
            var newLesson = new CourseLesson
            {
                Id = Guid.NewGuid(),
                SectionId = newSection.Id,
                Title = lesson.Title,
                Description = lesson.Description,
                Content = lesson.Content,
                VideoUrl = lesson.VideoUrl,
                ExternalUrl = lesson.ExternalUrl,
                ResourceUrl = lesson.ResourceUrl,
                LessonType = lesson.LessonType,
                IsFreePreview = lesson.IsFreePreview,
                IsRequired = lesson.IsRequired,
                AvailabilityDateUtc = lesson.AvailabilityDateUtc,
                PrerequisiteLessonId = null,
                DurationMinutes = lesson.DurationMinutes,
                Position = lesson.Position,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.CourseLessons.Add(newLesson);
            await dbContext.SaveChangesAsync(cancellationToken);

            foreach (var resource in lesson.Resources)
            {
                dbContext.LessonResources.Add(new LessonResource
                {
                    Id = Guid.NewGuid(),
                    LessonId = newLesson.Id,
                    Title = resource.Title,
                    Url = resource.Url,
                    FilePath = resource.FilePath,
                    ContentType = resource.ContentType,
                    FileSizeBytes = resource.FileSizeBytes,
                    CreatedAtUtc = DateTimeOffset.UtcNow
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { sectionId = newSection.Id });
    }

    [HttpPost("sections/reorder")]
    public async Task<IActionResult> ReorderSections(ReorderSectionsRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var sections = await dbContext.CourseSections
            .Where(s => s.CourseId == request.CourseId)
            .ToListAsync(cancellationToken);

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

        var maxPos = await dbContext.CourseLessons
            .Where(l => l.SectionId == request.SectionId)
            .MaxAsync(l => (int?)l.Position, cancellationToken) ?? 0;

        var lesson = new CourseLesson
        {
            Id = Guid.NewGuid(),
            SectionId = request.SectionId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            Content = request.Content,
            VideoUrl = request.VideoUrl,
            ExternalUrl = request.ExternalUrl,
            ResourceUrl = request.ResourceUrl,
            LessonType = Enum.Parse<LessonType>(request.LessonType),
            IsFreePreview = request.IsFreePreview,
            IsRequired = request.IsRequired,
            AvailabilityDateUtc = request.AvailabilityDateUtc,
            PrerequisiteLessonId = request.PrerequisiteLessonId,
            DurationMinutes = request.DurationMinutes,
            Position = maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseLessons.Add(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new LessonDto(lesson.Id, lesson.Title, lesson.Description, lesson.Content, lesson.VideoUrl,
            lesson.ExternalUrl, lesson.ResourceUrl, lesson.LessonType.ToString(), lesson.IsFreePreview,
            lesson.IsRequired, lesson.AvailabilityDateUtc, lesson.PrerequisiteLessonId,
            lesson.DurationMinutes, lesson.Position, new List<ResourceDto>(), null));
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
        if (request.Description != null) lesson.Description = request.Description.Trim();
        if (request.Content != null) lesson.Content = request.Content;
        if (request.VideoUrl != null) lesson.VideoUrl = request.VideoUrl;
        if (request.ExternalUrl != null) lesson.ExternalUrl = request.ExternalUrl;
        if (request.ResourceUrl != null) lesson.ResourceUrl = request.ResourceUrl;
        if (request.LessonType != null) lesson.LessonType = Enum.Parse<LessonType>(request.LessonType);
        if (request.IsFreePreview.HasValue) lesson.IsFreePreview = request.IsFreePreview.Value;
        if (request.IsRequired.HasValue) lesson.IsRequired = request.IsRequired.Value;
        if (request.AvailabilityDateUtc.HasValue) lesson.AvailabilityDateUtc = request.AvailabilityDateUtc.Value;
        if (request.PrerequisiteLessonId.HasValue) lesson.PrerequisiteLessonId = request.PrerequisiteLessonId.Value;
        if (request.DurationMinutes.HasValue) lesson.DurationMinutes = request.DurationMinutes.Value;
        lesson.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new LessonDto(lesson.Id, lesson.Title, lesson.Description, lesson.Content, lesson.VideoUrl,
            lesson.ExternalUrl, lesson.ResourceUrl, lesson.LessonType.ToString(), lesson.IsFreePreview,
            lesson.IsRequired, lesson.AvailabilityDateUtc, lesson.PrerequisiteLessonId,
            lesson.DurationMinutes, lesson.Position, new List<ResourceDto>(), null));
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

    [HttpPost("lessons/{lessonId:guid}/duplicate")]
    public async Task<IActionResult> DuplicateLesson(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .Include(l => l.Resources)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var maxPos = await dbContext.CourseLessons
            .Where(l => l.SectionId == lesson.SectionId)
            .MaxAsync(l => (int?)l.Position, cancellationToken) ?? 0;

        var newLesson = new CourseLesson
        {
            Id = Guid.NewGuid(),
            SectionId = lesson.SectionId,
            Title = $"{lesson.Title} (Copy)",
            Description = lesson.Description,
            Content = lesson.Content,
            VideoUrl = lesson.VideoUrl,
            ExternalUrl = lesson.ExternalUrl,
            ResourceUrl = lesson.ResourceUrl,
            LessonType = lesson.LessonType,
            IsFreePreview = lesson.IsFreePreview,
            IsRequired = lesson.IsRequired,
            AvailabilityDateUtc = lesson.AvailabilityDateUtc,
            PrerequisiteLessonId = null,
            DurationMinutes = lesson.DurationMinutes,
            Position = maxPos + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseLessons.Add(newLesson);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var resource in lesson.Resources)
        {
            dbContext.LessonResources.Add(new LessonResource
            {
                Id = Guid.NewGuid(),
                LessonId = newLesson.Id,
                Title = resource.Title,
                Url = resource.Url,
                FilePath = resource.FilePath,
                ContentType = resource.ContentType,
                FileSizeBytes = resource.FileSizeBytes,
                CreatedAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { lessonId = newLesson.Id });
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
            .FirstOrDefaultAsync(s => s.Id == request.TargetSectionId && s.CourseId == lesson.Section.CourseId, cancellationToken);
        if (targetSection is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target section not found" });

        lesson.SectionId = request.TargetSectionId;

        var maxPos = await dbContext.CourseLessons
            .Where(l => l.SectionId == request.TargetSectionId && l.Id != request.LessonId)
            .MaxAsync(l => (int?)l.Position, cancellationToken) ?? 0;
        lesson.Position = maxPos + 1;
        lesson.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Lesson moved" });
    }

    [HttpPost("{courseId:guid}/validate")]
    public async Task<IActionResult> ValidateCurriculum(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Sections).ThenInclude(s => s.Lessons).ThenInclude(l => l.Assessment)
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var errors = new List<string>();

        if (!course.Sections.Any())
            errors.Add("Course must have at least one section.");

        foreach (var section in course.Sections)
        {
            if (string.IsNullOrWhiteSpace(section.Title))
                errors.Add($"Section {section.Position} is missing a title.");
            if (!section.Lessons.Any())
                errors.Add($"Section '{section.Title}' has no lessons.");
            foreach (var lesson in section.Lessons)
            {
                if (string.IsNullOrWhiteSpace(lesson.Title))
                    errors.Add($"Lesson in section '{section.Title}' is missing a title.");
                if (lesson.LessonType == LessonType.VideoLecture && string.IsNullOrWhiteSpace(lesson.VideoUrl))
                    errors.Add($"Video lecture '{lesson.Title}' is missing a video URL.");
                if (lesson.LessonType == LessonType.ExternalLink && string.IsNullOrWhiteSpace(lesson.ExternalUrl))
                    errors.Add($"External link '{lesson.Title}' is missing a URL.");
                if (lesson.LessonType == LessonType.PdfResource && string.IsNullOrWhiteSpace(lesson.ResourceUrl))
                    errors.Add($"PDF resource '{lesson.Title}' is missing a resource URL.");
            }
        }

        var isValid = errors.Count == 0;
        return Ok(new { isValid, errors });
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record CurriculumDto(Guid CourseId, IReadOnlyCollection<SectionDto> Sections);
    public sealed record SectionDto(Guid Id, string Title, string Description, List<string> LearningObjectives,
        bool IsAvailable, DateTimeOffset? AvailabilityDateUtc, Dictionary<string, object?> CompletionRequirements,
        int Position, IReadOnlyCollection<LessonDto> Lessons);
    public sealed record LessonDto(Guid Id, string Title, string Description, string? Content, string? VideoUrl,
        string? ExternalUrl, string? ResourceUrl, string LessonType, bool IsFreePreview, bool IsRequired,
        DateTimeOffset? AvailabilityDateUtc, Guid? PrerequisiteLessonId,
        int DurationMinutes, int Position, IReadOnlyCollection<ResourceDto> Resources,
        AssessmentDto? Assessment);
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
}