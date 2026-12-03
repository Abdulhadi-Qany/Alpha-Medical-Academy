using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Learning;
using AlphaMedicalAcademy.Server.Services.Storage;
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
    IStorageService storageService,
    ILearningEligibilityService eligibility,
    ILogger<EducationalResourceController> logger) : ControllerBase
{
    [HttpGet("lesson/{lessonId:guid}")]
    public async Task<IActionResult> GetLessonResources(
        Guid lessonId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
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

        var resources = lesson.EducationalResources.AsQueryable();
        if (!includeInactive) resources = resources.Where(r => r.IsDownloadable || r.IsPreviewable);

        return Ok(resources.Select(r => new ResourceDto(
            r.Id, r.Title, r.Description, r.StorageKey, r.FilePath, r.OriginalFileName, r.ContentType,
            r.FileSizeBytes, r.ExternalUrl, r.ResourceType.ToString(), r.AccessLevel.ToString(),
            r.IsDownloadable, r.IsPreviewable, r.SourceReference, r.Citation, r.Authors,
            r.PublicationYear, r.Doi, r.Isbn, r.Version, r.VersionNumber,
            r.Caption, r.AltText, r.ContentLanguage, r.Transcript,
            r.DownloadCount, r.PreviewCount,
            r.CreatedAtUtc, r.UpdatedAtUtc)).ToList());
    }

    [HttpPost("lesson/{lessonId:guid}/upload")]
    [RequestSizeLimit(200_000_000)] // 200 MB max request
    public async Task<IActionResult> UploadResource(
        Guid lessonId,
        [FromForm] UploadResourceRequest request,
        CancellationToken cancellationToken = default)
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

        if (!storageService.IsMimeTypeAllowed(request.File.ContentType))
            return BadRequest(new ProblemDetails { Status = 400, Title = $"File type '{request.File.ContentType}' is not allowed" });

        if (request.File.Length > storageService.GetMaxFileSize())
            return BadRequest(new ProblemDetails { Status = 400, Title = $"File exceeds {storageService.GetMaxFileSize() / (1024 * 1024)} MB limit" });

        // Malware scan placeholder
        var scanResult = await ScanFileAsync(request.File, cancellationToken);
        if (!scanResult.IsClean)
            return BadRequest(new ProblemDetails { Status = 400, Title = scanResult.Message ?? "File failed security scan" });

        await using var fileStream = request.File.OpenReadStream();
        var uploadResult = await storageService.UploadResourceAsync(
            fileStream,
            request.File.FileName,
            request.File.ContentType,
            lessonId,
            cancellationToken);

        var resource = new EducationalResource
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            Title = string.IsNullOrWhiteSpace(request.Title) ? request.File.FileName : request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            StorageKey = uploadResult.StorageKey,
            FilePath = uploadResult.PublicUrl,
            OriginalFileName = request.File.FileName,
            ContentType = request.File.ContentType,
            FileSizeBytes = request.File.Length,
            ResourceType = Enum.Parse<ResourceType>(request.ResourceType),
            AccessLevel = Enum.Parse<ResourceAccessLevel>(request.AccessLevel),
            IsDownloadable = request.IsDownloadable,
            IsPreviewable = request.IsPreviewable,
            SourceReference = request.SourceReference,
            Citation = request.Citation,
            Authors = request.Authors,
            PublicationYear = request.PublicationYear,
            Doi = request.Doi,
            Isbn = request.Isbn,
            Version = "1.0",
            VersionNumber = 1,
            Caption = request.Caption,
            AltText = request.AltText,
            ContentLanguage = request.ContentLanguage ?? "en",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.EducationalResources.Add(resource);
        await dbContext.SaveChangesAsync(cancellationToken);

        await LogAuditAsync(resource.Id, "ResourceCreated", userId,
            null, JsonSerializer.Serialize(new { resource.Title, resource.StorageKey, resource.ResourceType, resource.AccessLevel }), cancellationToken);

        return CreatedAtAction(nameof(GetResource), new { resourceId = resource.Id },
            new ResourceDto(resource.Id, resource.Title, resource.Description, resource.StorageKey, resource.FilePath,
                resource.OriginalFileName, resource.ContentType, resource.FileSizeBytes,
                resource.ExternalUrl, resource.ResourceType.ToString(), resource.AccessLevel.ToString(),
                resource.IsDownloadable, resource.IsPreviewable, resource.SourceReference,
                resource.Citation, resource.Authors, resource.PublicationYear, resource.Doi, resource.Isbn,
                resource.Version, resource.VersionNumber, resource.Caption, resource.AltText,
                resource.ContentLanguage, resource.Transcript,
                resource.DownloadCount, resource.PreviewCount,
                resource.CreatedAtUtc, resource.UpdatedAtUtc));
    }

    [HttpPost("lesson/{lessonId:guid}/upload-multipart")]
    [RequestSizeLimit(200_000_000)]
    public async Task<IActionResult> UploadResourceMultipart(
        Guid lessonId,
        [FromForm] MultipartUploadRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId && !lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (!storageService.IsMimeTypeAllowed(request.ContentType))
            return BadRequest(new ProblemDetails { Status = 400, Title = $"File type '{request.ContentType}' is not allowed" });

        var storageKey = storageService.GenerateStorageKey(lessonId, request.FileName);
        var chunks = request.Chunks.Select(c => Convert.FromBase64String(c)).ToAsyncEnumerable();

        var uploadResult = await storageService.UploadResourceMultipartAsync(
            storageKey, request.ContentType, request.FileName, chunks, cancellationToken);

        var resource = new EducationalResource
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            Title = string.IsNullOrWhiteSpace(request.Title) ? request.FileName : request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            StorageKey = uploadResult.StorageKey,
            FilePath = uploadResult.PublicUrl,
            OriginalFileName = request.FileName,
            ContentType = request.ContentType,
            FileSizeBytes = uploadResult.FileSizeBytes,
            ResourceType = Enum.Parse<ResourceType>(request.ResourceType),
            AccessLevel = Enum.Parse<ResourceAccessLevel>(request.AccessLevel),
            IsDownloadable = request.IsDownloadable,
            IsPreviewable = request.IsPreviewable,
            SourceReference = request.SourceReference,
            Caption = request.Caption,
            AltText = request.AltText,
            ContentLanguage = request.ContentLanguage ?? "en",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.EducationalResources.Add(resource);
        await dbContext.SaveChangesAsync(cancellationToken);

        await LogAuditAsync(resource.Id, "ResourceCreatedMultipart", userId,
            null, JsonSerializer.Serialize(new { resource.Title, resource.StorageKey }), cancellationToken);

        return CreatedAtAction(nameof(GetResource), new { resourceId = resource.Id },
            new ResourceDto(resource.Id, resource.Title, resource.Description, resource.StorageKey, resource.FilePath,
                resource.OriginalFileName, resource.ContentType, resource.FileSizeBytes,
                resource.ExternalUrl, resource.ResourceType.ToString(), resource.AccessLevel.ToString(),
                resource.IsDownloadable, resource.IsPreviewable, resource.SourceReference,
                resource.Citation, resource.Authors, resource.PublicationYear, resource.Doi, resource.Isbn,
                resource.Version, resource.VersionNumber, resource.Caption, resource.AltText,
                resource.ContentLanguage, resource.Transcript,
                resource.DownloadCount, resource.PreviewCount,
                resource.CreatedAtUtc, resource.UpdatedAtUtc));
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

        return Ok(new ResourceDto(resource.Id, resource.Title, resource.Description, resource.StorageKey, resource.FilePath,
            resource.OriginalFileName, resource.ContentType, resource.FileSizeBytes,
            resource.ExternalUrl, resource.ResourceType.ToString(), resource.AccessLevel.ToString(),
            resource.IsDownloadable, resource.IsPreviewable, resource.SourceReference,
            resource.Citation, resource.Authors, resource.PublicationYear, resource.Doi, resource.Isbn,
            resource.Version, resource.VersionNumber, resource.Caption, resource.AltText,
            resource.ContentLanguage, resource.Transcript,
            resource.DownloadCount, resource.PreviewCount,
            resource.CreatedAtUtc, resource.UpdatedAtUtc));
    }

    [HttpGet("{resourceId:guid}/download")]
    [AllowAnonymous] // Learners can download via signed URL
    public async Task<IActionResult> DownloadResource(
        Guid resourceId,
        [FromQuery] string? token = null,
        CancellationToken cancellationToken = default)
    {
        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        // Check access
        Guid? userId = null;
        var isAdmin = false;
        if (TryGetUserId(out var parsedUserId))
        {
            userId = parsedUserId;
            isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.Value.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        }

        var hasAccess = await CheckResourceAccessAsync(resource, userId, isAdmin, token, cancellationToken);
        if (!hasAccess)
            return StatusCode(403, new ProblemDetails { Status = 403, Title = "Access denied to this resource" });

        if (!resource.IsDownloadable)
            return StatusCode(403, new ProblemDetails { Status = 403, Title = "Resource download is not allowed" });

        if (!string.IsNullOrEmpty(resource.StorageKey))
        {
            var downloadInfo = await storageService.DownloadResourceAsync(resource.StorageKey, cancellationToken);
            if (downloadInfo is null)
                return NotFound(new ProblemDetails { Status = 404, Title = "Resource file not found in storage" });

            resource.DownloadCount++;
            await dbContext.SaveChangesAsync(cancellationToken);

            return File(downloadInfo.Content, downloadInfo.ContentType, downloadInfo.FileName, enableRangeProcessing: true);
        }

        // Fallback to local file path
        if (!string.IsNullOrEmpty(resource.FilePath) && System.IO.File.Exists(resource.FilePath))
        {
            resource.DownloadCount++;
            await dbContext.SaveChangesAsync(cancellationToken);

            return PhysicalFile(resource.FilePath, resource.ContentType ?? "application/octet-stream", resource.OriginalFileName, enableRangeProcessing: true);
        }

        return NotFound(new ProblemDetails { Status = 404, Title = "Resource file not found" });
    }

    [HttpGet("{resourceId:guid}/signed-url")]
    public async Task<IActionResult> GetSignedDownloadUrl(
        Guid resourceId,
        [FromQuery] int? expiryMinutes = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (string.IsNullOrEmpty(resource.StorageKey))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Resource does not support signed URLs" });

        var expiry = expiryMinutes.HasValue ? TimeSpan.FromMinutes(expiryMinutes.Value) : (TimeSpan?)null;
        var signedUrl = await storageService.GetSignedDownloadUrlAsync(resource.StorageKey, expiry, cancellationToken);

        return Ok(new { url = signedUrl.Url, expiresAt = signedUrl.ExpiresAt });
    }

    [HttpGet("{resourceId:guid}/preview")]
    [AllowAnonymous]
    public async Task<IActionResult> PreviewResource(
        Guid resourceId,
        [FromQuery] string? token = null,
        CancellationToken cancellationToken = default)
    {
        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        Guid? userId = null;
        var isAdmin = false;
        if (TryGetUserId(out var parsedUserId))
        {
            userId = parsedUserId;
            isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.Value.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        }

        var hasAccess = await CheckResourceAccessAsync(resource, userId, isAdmin, token, cancellationToken);
        if (!hasAccess)
            return StatusCode(403, new ProblemDetails { Status = 403, Title = "Access denied to this resource" });

        if (!resource.IsPreviewable)
            return StatusCode(403, new ProblemDetails { Status = 403, Title = "Resource preview is not allowed" });

        resource.PreviewCount++;
        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrEmpty(resource.StorageKey))
        {
            var downloadInfo = await storageService.DownloadResourceAsync(resource.StorageKey, cancellationToken);
            if (downloadInfo is not null)
            {
                return File(downloadInfo.Content, downloadInfo.ContentType, downloadInfo.FileName, enableRangeProcessing: true);
            }
        }

        if (!string.IsNullOrEmpty(resource.FilePath) && System.IO.File.Exists(resource.FilePath))
        {
            return PhysicalFile(resource.FilePath, resource.ContentType ?? "application/octet-stream", resource.OriginalFileName, enableRangeProcessing: true);
        }

        if (!string.IsNullOrEmpty(resource.ExternalUrl))
        {
            return Redirect(resource.ExternalUrl);
        }

        return NotFound(new ProblemDetails { Status = 404, Title = "Resource not available for preview" });
    }

    [HttpPut("{resourceId:guid}")]
    public async Task<IActionResult> UpdateResource(
        Guid resourceId,
        [FromForm] UpdateResourceRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var oldValues = new
        {
            resource.Title, resource.Description, resource.ResourceType, resource.AccessLevel,
            resource.IsDownloadable, resource.IsPreviewable, resource.SourceReference,
            resource.Citation, resource.Authors, resource.PublicationYear, resource.Doi, resource.Isbn,
            resource.Caption, resource.AltText, resource.ContentLanguage
        };

        if (!string.IsNullOrWhiteSpace(request.Title)) resource.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Description)) resource.Description = request.Description.Trim();
        if (!string.IsNullOrWhiteSpace(request.ResourceType)) resource.ResourceType = Enum.Parse<ResourceType>(request.ResourceType);
        if (!string.IsNullOrWhiteSpace(request.AccessLevel)) resource.AccessLevel = Enum.Parse<ResourceAccessLevel>(request.AccessLevel);
        if (request.IsDownloadable.HasValue) resource.IsDownloadable = request.IsDownloadable.Value;
        if (request.IsPreviewable.HasValue) resource.IsPreviewable = request.IsPreviewable.Value;
        if (!string.IsNullOrWhiteSpace(request.SourceReference)) resource.SourceReference = request.SourceReference;
        if (!string.IsNullOrWhiteSpace(request.Citation)) resource.Citation = request.Citation;
        if (!string.IsNullOrWhiteSpace(request.Authors)) resource.Authors = request.Authors;
        if (!string.IsNullOrWhiteSpace(request.PublicationYear)) resource.PublicationYear = request.PublicationYear;
        if (!string.IsNullOrWhiteSpace(request.Doi)) resource.Doi = request.Doi;
        if (!string.IsNullOrWhiteSpace(request.Isbn)) resource.Isbn = request.Isbn;
        if (!string.IsNullOrWhiteSpace(request.Caption)) resource.Caption = request.Caption;
        if (!string.IsNullOrWhiteSpace(request.AltText)) resource.AltText = request.AltText;
        if (!string.IsNullOrWhiteSpace(request.ContentLanguage)) resource.ContentLanguage = request.ContentLanguage;

        // Handle file replacement with versioning
        if (request.ReplacementFile is not null && request.ReplacementFile.Length > 0)
        {
            if (!storageService.IsMimeTypeAllowed(request.ReplacementFile.ContentType))
                return BadRequest(new ProblemDetails { Status = 400, Title = $"File type '{request.ReplacementFile.ContentType}' is not allowed" });

            if (request.ReplacementFile.Length > storageService.GetMaxFileSize())
                return BadRequest(new ProblemDetails { Status = 400, Title = $"File exceeds {storageService.GetMaxFileSize() / (1024 * 1024)} MB limit" });

            var scanResult = await ScanFileAsync(request.ReplacementFile, cancellationToken);
            if (!scanResult.IsClean)
                return BadRequest(new ProblemDetails { Status = 400, Title = scanResult.Message ?? "File failed security scan" });

            // Create new version
            var newVersion = new EducationalResource
            {
                Id = Guid.NewGuid(),
                LessonId = resource.LessonId,
                Title = resource.Title,
                Description = resource.Description,
                ResourceType = resource.ResourceType,
                AccessLevel = resource.AccessLevel,
                IsDownloadable = resource.IsDownloadable,
                IsPreviewable = resource.IsPreviewable,
                SourceReference = resource.SourceReference,
                Citation = resource.Citation,
                Authors = resource.Authors,
                PublicationYear = resource.PublicationYear,
                Doi = resource.Doi,
                Isbn = resource.Isbn,
                Version = IncrementVersion(resource.Version),
                VersionNumber = resource.VersionNumber + 1,
                PreviousVersionId = resource.Id,
                Caption = resource.Caption,
                AltText = resource.AltText,
                ContentLanguage = resource.ContentLanguage,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };

            await using var fileStream = request.ReplacementFile.OpenReadStream();
            var uploadResult = await storageService.UploadResourceAsync(
                fileStream,
                request.ReplacementFile.FileName,
                request.ReplacementFile.ContentType,
                resource.LessonId,
                cancellationToken);

            newVersion.StorageKey = uploadResult.StorageKey;
            newVersion.FilePath = uploadResult.PublicUrl;
            newVersion.OriginalFileName = request.ReplacementFile.FileName;
            newVersion.ContentType = request.ReplacementFile.ContentType;
            newVersion.FileSizeBytes = request.ReplacementFile.Length;

            // Mark old version as superseded
            resource.UpdatedAtUtc = DateTimeOffset.UtcNow;

            dbContext.EducationalResources.Add(newVersion);
            await dbContext.SaveChangesAsync(cancellationToken);

            await LogAuditAsync(newVersion.Id, "ResourceVersionCreated", userId,
                JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(new
                {
                    newVersion.Title, newVersion.StorageKey, newVersion.Version, newVersion.VersionNumber,
                    newVersion.PreviousVersionId
                }), cancellationToken);

            return Ok(new ResourceDto(newVersion.Id, newVersion.Title, newVersion.Description, newVersion.StorageKey, newVersion.FilePath,
                newVersion.OriginalFileName, newVersion.ContentType, newVersion.FileSizeBytes,
                newVersion.ExternalUrl, newVersion.ResourceType.ToString(), newVersion.AccessLevel.ToString(),
                newVersion.IsDownloadable, newVersion.IsPreviewable, newVersion.SourceReference,
                newVersion.Citation, newVersion.Authors, newVersion.PublicationYear, newVersion.Doi, newVersion.Isbn,
                newVersion.Version, newVersion.VersionNumber, newVersion.Caption, newVersion.AltText,
                newVersion.ContentLanguage, newVersion.Transcript,
                newVersion.DownloadCount, newVersion.PreviewCount,
                newVersion.CreatedAtUtc, newVersion.UpdatedAtUtc));
        }

        resource.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var newValues = new
        {
            resource.Title, resource.Description, resource.ResourceType, resource.AccessLevel,
            resource.IsDownloadable, resource.IsPreviewable, resource.SourceReference,
            resource.Citation, resource.Authors, resource.PublicationYear, resource.Doi, resource.Isbn,
            resource.Caption, resource.AltText, resource.ContentLanguage
        };

        await LogAuditAsync(resource.Id, "ResourceUpdated", userId,
            JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(newValues), cancellationToken);

        return NoContent();
    }

    [HttpDelete("{resourceId:guid}")]
    public async Task<IActionResult> DeleteResource(Guid resourceId, [FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (!force && (resource.DownloadCount > 0 || resource.PreviewCount > 0))
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Cannot delete a resource that has been downloaded or previewed.",
                Detail = $"This resource has {resource.DownloadCount} download(s) and {resource.PreviewCount} preview(s). Use force=true to delete anyway."
            });

        if (!string.IsNullOrEmpty(resource.StorageKey))
        {
            await storageService.DeleteResourceAsync(resource.StorageKey, cancellationToken);
        }

        // Also delete old file if exists
        if (!string.IsNullOrEmpty(resource.FilePath) && System.IO.File.Exists(resource.FilePath))
        {
            System.IO.File.Delete(resource.FilePath);
        }

        await LogAuditAsync(resource.Id, "ResourceDeleted", userId,
            JsonSerializer.Serialize(new { resource.Title, resource.StorageKey }), null, cancellationToken);

        dbContext.EducationalResources.Remove(resource);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("{resourceId:guid}/versions")]
    public async Task<IActionResult> GetResourceVersions(Guid resourceId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        // Get all versions in the chain
        var versions = new List<EducationalResource>();
        var current = resource;

        // Go back to first version
        while (current.PreviousVersionId.HasValue)
        {
            var prev = await dbContext.EducationalResources.FindAsync([current.PreviousVersionId.Value], cancellationToken);
            if (prev is null) break;
            versions.Add(prev);
            current = prev;
        }
        versions.Reverse();
        versions.Add(resource);

        // Get next versions
        var nextVersions = await dbContext.EducationalResources
            .Where(r => r.PreviousVersionId == resource.Id)
            .OrderBy(r => r.VersionNumber)
            .ToListAsync(cancellationToken);
        versions.AddRange(nextVersions);

        return Ok(versions.Select(v => new ResourceVersionDto(
            v.Id, v.Version, v.VersionNumber, v.StorageKey, v.FilePath,
            v.OriginalFileName, v.ContentType, v.FileSizeBytes,
            v.CreatedAtUtc, v.UpdatedAtUtc, v.PreviousVersionId)));
    }

    [HttpGet("validate-mime")]
    public IActionResult ValidateMimeType([FromQuery] string contentType)
    {
        var isAllowed = storageService.IsMimeTypeAllowed(contentType);
        return Ok(new { isAllowed, contentType });
    }

    [HttpGet("{resourceId:guid}/audit")]
    public async Task<IActionResult> GetResourceAudit(
        Guid resourceId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var resource = await dbContext.EducationalResources
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course).ThenInclude(c => c.Instructors)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is null) return NotFound(new ProblemDetails { Status = 404, Title = "Resource not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && resource.Lesson.Section.Course.InstructorUserId != userId && !resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var query = dbContext.ResourceAudits.AsNoTracking().Where(a => a.ResourceId == resourceId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<ResourceAuditDto>(items.Select(a => new ResourceAuditDto(
            a.Id, a.Action, a.UserId, a.UserName, a.OldValuesJson, a.NewValuesJson,
            a.IpAddress, a.UserAgent, a.CreatedAtUtc)).ToList(), page, pageSize, total));
    }

    private async Task<bool> CheckResourceAccessAsync(
        EducationalResource resource,
        Guid? userId,
        bool isAdmin,
        string? token,
        CancellationToken cancellationToken)
    {
        if (isAdmin) return true;

        // Check if access is public
        if (resource.AccessLevel == ResourceAccessLevel.Public) return true;

        // Validate signed token if provided
        if (!string.IsNullOrEmpty(token))
        {
            // Token validation would be implemented here
            // For now, we'll check if user is enrolled
        }

        if (!userId.HasValue) return false;

        // Check if user is instructor of the course
        if (resource.Lesson.Section.Course.InstructorUserId == userId.Value) return true;
        if (resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId.Value && ci.IsCourseOwner)) return true;

        // Check enrollment for enrolled students access
        if (resource.AccessLevel == ResourceAccessLevel.EnrolledStudents)
        {
            var result = await eligibility.CheckContentAccessAsync(userId.Value, resource.Lesson.Section.CourseId, cancellationToken);
            return result.CanAccessContent;
        }

        // Check instructor-only access
        if (resource.AccessLevel == ResourceAccessLevel.InstructorsOnly)
        {
            return resource.Lesson.Section.Course.InstructorUserId == userId.Value ||
                   resource.Lesson.Section.Course.Instructors.Any(ci => ci.InstructorUserId == userId.Value);
        }

        return false;
    }

    private async Task<ScanResult> ScanFileAsync(IFormFile file, CancellationToken cancellationToken)
    {
        // Placeholder for malware scanning integration
        // In production, integrate with ClamAV, Windows Defender, or cloud scanning service
        await Task.CompletedTask;
        return new ScanResult(true);
    }

    private static string IncrementVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version)) return "1.0";
        var parts = version.Split('.');
        if (parts.Length >= 2 && int.TryParse(parts[^1], out var minor))
        {
            parts[^1] = (minor + 1).ToString();
            return string.Join(".", parts);
        }
        return version + ".1";
    }

    private async Task LogAuditAsync(Guid resourceId, string action, Guid userId, string? oldValues, string? newValues, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        var audit = new ResourceAudit
        {
            Id = Guid.NewGuid(),
            ResourceId = resourceId,
            Action = action,
            UserId = userId,
            UserName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown",
            OldValuesJson = oldValues,
            NewValuesJson = newValues,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(Request.Headers.UserAgent.ToString().Length, 512)],
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.ResourceAudits.Add(audit);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record ResourceDto(Guid Id, string Title, string Description, string? StorageKey, string? FilePath,
        string? OriginalFileName, string? ContentType, long FileSizeBytes, string? ExternalUrl,
        string ResourceType, string AccessLevel, bool IsDownloadable, bool IsPreviewable,
        string? SourceReference, string? Citation, string? Authors, string? PublicationYear,
        string? Doi, string? Isbn, string Version, int VersionNumber,
        string? Caption, string? AltText, string? ContentLanguage, string? Transcript,
        int DownloadCount, int PreviewCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record ResourceVersionDto(Guid Id, string Version, int VersionNumber, string? StorageKey, string? FilePath,
        string? OriginalFileName, string? ContentType, long FileSizeBytes,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, Guid? PreviousVersionId);

    public sealed record UploadResourceRequest(
        [Required] IFormFile File,
        [Required] string Title,
        [StringLength(2000)] string? Description,
        [Required] string ResourceType,
        [Required] string AccessLevel,
        bool IsDownloadable = true,
        bool IsPreviewable = true,
        string? SourceReference = null,
        string? Citation = null,
        string? Authors = null,
        string? PublicationYear = null,
        string? Doi = null,
        string? Isbn = null,
        string? Caption = null,
        string? AltText = null,
        string? ContentLanguage = null);

    public sealed record MultipartUploadRequest(
        [Required] string Title,
        [StringLength(2000)] string? Description,
        [Required] string FileName,
        [Required] string ContentType,
        [Required] string ResourceType,
        [Required] string AccessLevel,
        [Required] List<string> Chunks,
        bool IsDownloadable = true,
        bool IsPreviewable = true,
        string? SourceReference = null,
        string? Caption = null,
        string? AltText = null,
        string? ContentLanguage = null);

    public sealed record UpdateResourceRequest(
        [StringLength(200)] string? Title,
        [StringLength(2000)] string? Description,
        string? ResourceType,
        string? AccessLevel,
        bool? IsDownloadable,
        bool? IsPreviewable,
        string? SourceReference,
        string? Citation,
        string? Authors,
        string? PublicationYear,
        string? Doi,
        string? Isbn,
        string? Caption,
        string? AltText,
        string? ContentLanguage,
        IFormFile? ReplacementFile);

    public sealed record ResourceAuditDto(Guid Id, string Action, Guid? UserId, string? UserName,
        string? OldValuesJson, string? NewValuesJson, string? IpAddress, string? UserAgent, DateTimeOffset CreatedAtUtc);

    public sealed record PagedResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);

    public sealed record ScanResult(bool IsClean, string? Message = null);
}