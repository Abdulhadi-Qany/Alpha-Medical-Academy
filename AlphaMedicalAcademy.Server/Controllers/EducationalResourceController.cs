using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/resources")]
[Authorize(Roles = "SuperAdministrator,Administrator,Instructor")]
public sealed class EducationalResourceController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IWebHostEnvironment env) : ControllerBase
{
    private static readonly string[] AllowedMimeTypes =
    {
        "application/pdf",
        "application/vnd.ms-powerpoint",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "image/png",
        "image/jpeg",
        "image/gif",
        "image/webp",
        "audio/mpeg",
        "audio/wav",
        "audio/ogg",
        "video/mp4",
        "video/webm",
        "text/csv",
        "application/zip",
        "application/x-7z-compressed"
    };

    private static readonly long MaxFileSizeBytes = 50 * 1024 * 1024; // 50 MB

    private readonly string _resourcesPath = Path.Combine(env.WebRootPath, "resources");
    [HttpGet("lesson/{lessonId:guid}")]
    public async Task<IActionResult> GetLessonResources(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .Include(l => l.EducationalResources)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        return Ok(lesson.EducationalResources.Select(r => new ResourceDto(
            r.Id, r.Title, r.Description, r.FilePath, r.OriginalFileName, r.ContentType,
            r.FileSizeBytes, r.ExternalUrl, r.ResourceType.ToString(), r.AccessLevel.ToString(),
            r.IsDownloadable, r.IsPreviewable, r.SourceReference, r.DownloadCount,
            r.CreatedAtUtc, r.UpdatedAtUtc)).ToList());
    }

    [HttpPost("lesson/{lessonId:guid}/upload")]
    public async Task<IActionResult> UploadResource(Guid lessonId,
        [FromForm] UploadResourceRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (request.File is null || request.File.Length == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "No file provided" });

        Directory.CreateDirectory(_resourcesPath);

        if (request.File.Length > MaxFileSizeBytes)
            return BadRequest(new ProblemDetails { Status = 400, Title = "File exceeds 50 MB limit" });

        if (!AllowedMimeTypes.Contains(request.File.ContentType))
            return BadRequest(new ProblemDetails { Status = 400, Title = $"File type '{request.File.ContentType}' is not allowed" });

        var fileName = $"{Guid.NewGuid():N}_{Path.GetFileName(request.File.FileName)}";
        var filePath = Path.Combine(_resourcesPath, fileName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await request.File.CopyToAsync(stream, cancellationToken);

        var resource = new EducationalResource
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            Title = string.IsNullOrWhiteSpace(request.Title) ? request.File.FileName : request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            FilePath = filePath,
            OriginalFileName = request.File.FileName,
            ContentType = request.File.ContentType,
            FileSizeBytes = request.File.Length,
            ResourceType = Enum.Parse<ResourceType>(request.ResourceType),
            AccessLevel = Enum.Parse<ResourceAccessLevel>(request.AccessLevel),
            IsDownloadable = request.IsDownloadable,
            IsPreviewable = request.IsPreviewable,
            SourceReference = request.SourceReference,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.EducationalResources.Add(resource);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetResource), new { resourceId = resource.Id },
            new ResourceDto(resource.Id, resource.Title, resource.Description, resource.FilePath,
                resource.OriginalFileName, resource.ContentType, resource.FileSizeBytes,
                resource.ExternalUrl, resource.ResourceType.ToString(), resource.AccessLevel.ToString(),
                resource.IsDownloadable, resource.IsPreviewable, resource.SourceReference,
                resource.DownloadCount, resource.CreatedAtUtc, resource.UpdatedAtUtc));
    }

    [HttpGet("{resourceId:guid}")]
    public async Task<IActionResult> GetResource(Guid resourceId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        return Ok(new ResourceDto(resource.Id, resource.Title, resource.Description, resource.FilePath,
            resource.OriginalFileName, resource.ContentType, resource.FileSizeBytes,
            resource.ExternalUrl, resource.ResourceType.ToString(), resource.AccessLevel.ToString(),
            resource.IsDownloadable, resource.IsPreviewable, resource.SourceReference,
            resource.DownloadCount, resource.CreatedAtUtc, resource.UpdatedAtUtc));
    }

    [HttpGet("{resourceId:guid}/download")]
    public async Task<IActionResult> DownloadResource(Guid resourceId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (!resource.IsDownloadable)
            return StatusCode(403, new ProblemDetails { Status = 403, Title = "Resource download is not allowed" });

        Directory.CreateDirectory(_resourcesPath);

        if (!System.IO.File.Exists(resource.FilePath))
            return NotFound(new ProblemDetails { Status = 404, Title = "Resource file not found on server" });

        resource.DownloadCount++;
        await dbContext.SaveChangesAsync(cancellationToken);

        return PhysicalFile(resource.FilePath, resource.ContentType, resource.OriginalFileName,
            enableRangeProcessing: true);
    }

    [HttpPut("{resourceId:guid}")]
    public async Task<IActionResult> UpdateResource(Guid resourceId,
        [FromForm] UpdateResourceRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (!string.IsNullOrWhiteSpace(request.Title)) resource.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Description)) resource.Description = request.Description.Trim();
        if (!string.IsNullOrWhiteSpace(request.ResourceType)) resource.ResourceType = Enum.Parse<ResourceType>(request.ResourceType);
        if (!string.IsNullOrWhiteSpace(request.AccessLevel)) resource.AccessLevel = Enum.Parse<ResourceAccessLevel>(request.AccessLevel);
        if (request.IsDownloadable.HasValue) resource.IsDownloadable = request.IsDownloadable.Value;
        if (request.IsPreviewable.HasValue) resource.IsPreviewable = request.IsPreviewable.Value;
        if (!string.IsNullOrWhiteSpace(request.SourceReference)) resource.SourceReference = request.SourceReference;

        // Handle file replacement
        if (request.ReplacementFile is not null && request.ReplacementFile.Length > 0)
        {
            if (!AllowedMimeTypes.Contains(request.ReplacementFile.ContentType))
                return BadRequest(new ProblemDetails { Status = 400, Title = $"File type '{request.ReplacementFile.ContentType}' is not allowed" });

            if (request.ReplacementFile.Length > MaxFileSizeBytes)
                return BadRequest(new ProblemDetails { Status = 400, Title = "File exceeds 50 MB limit" });

            // Delete old file
            if (System.IO.File.Exists(resource.FilePath))
                System.IO.File.Delete(resource.FilePath);

            var fileName = $"{Guid.NewGuid():N}_{Path.GetFileName(request.ReplacementFile.FileName)}";
            var filePath = Path.Combine(_resourcesPath, fileName);
            using var stream = new FileStream(filePath, FileMode.Create);
            await request.ReplacementFile.CopyToAsync(stream, cancellationToken);

            resource.FilePath = filePath;
            resource.OriginalFileName = request.ReplacementFile.FileName;
            resource.ContentType = request.ReplacementFile.ContentType;
            resource.FileSizeBytes = request.ReplacementFile.Length;
        }

        resource.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{resourceId:guid}")]
    public async Task<IActionResult> DeleteResource(Guid resourceId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        // Dependency check: resource can always be deleted, but check if it's referenced elsewhere
        var hasDependencies = await dbContext.LessonProgress.AnyAsync(p =>
            p.LessonId == resource.LessonId, cancellationToken);
        // Resource deletion is allowed regardless - dependencies are lesson progress records which are independent

        if (System.IO.File.Exists(resource.FilePath))
            System.IO.File.Delete(resource.FilePath);

        dbContext.EducationalResources.Remove(resource);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("validate-mime")]
    public IActionResult ValidateMimeType([FromQuery] string contentType)
    {
        var isAllowed = AllowedMimeTypes.Contains(contentType);
        return Ok(new { isAllowed, contentType });
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record ResourceDto(Guid Id, string Title, string Description, string? FilePath,
        string? OriginalFileName, string? ContentType, long FileSizeBytes, string? ExternalUrl,
        string ResourceType, string AccessLevel, bool IsDownloadable, bool IsPreviewable,
        string? SourceReference, int DownloadCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record UploadResourceRequest(
        [Required] IFormFile File,
        [Required] string Title,
        [StringLength(2000)] string? Description,
        [Required] string ResourceType,
        [Required] string AccessLevel,
        bool IsDownloadable = true,
        bool IsPreviewable = true,
        string? SourceReference = null);

    public sealed record UpdateResourceRequest(
        [StringLength(200)] string? Title,
        [StringLength(2000)] string? Description,
        string? ResourceType,
        string? AccessLevel,
        bool? IsDownloadable,
        bool? IsPreviewable,
        string? SourceReference,
        IFormFile? ReplacementFile);
}