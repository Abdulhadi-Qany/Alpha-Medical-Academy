using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/media")]
[Authorize(Roles = "SuperAdministrator,Administrator,Instructor")]
public sealed class InstructorMediaLibraryController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLibrary(
        [FromQuery] string? search,
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 24,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator") ||
            await userManager.IsInRoleAsync(user, "Administrator");
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var resources = await dbContext.EducationalResources.AsNoTracking()
            .Include(resource => resource.Lesson).ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course)
            .ThenInclude(course => course.Instructors)
            .ToListAsync(cancellationToken);
        var videos = await dbContext.VideoAssets.AsNoTracking()
            .Include(asset => asset.Subtitles)
            .Include(asset => asset.Transcripts)
            .Include(asset => asset.LessonMappings).ThenInclude(mapping => mapping.Lesson)
            .ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course)
            .ThenInclude(course => course.Instructors)
            .ToListAsync(cancellationToken);

        var items = new List<MediaLibraryItem>();
        foreach (var resource in resources)
        {
            var course = resource.Lesson.Section.Course;
            if (!isAdmin && course.InstructorUserId != userId &&
                !course.Instructors.Any(instructor => instructor.InstructorUserId == userId))
                continue;
            items.Add(new MediaLibraryItem(
                $"resource:{resource.Id}", "resource", resource.Id, resource.Title,
                resource.ResourceType.ToString(), resource.ContentType, resource.FileSizeBytes,
                resource.UpdatedAtUtc, resource.IsPreviewable ? "Ready" : "Inactive",
                resource.StorageKey, resource.FilePath, resource.Caption, resource.Transcript,
                course.Id, course.Title, resource.Lesson.Id, resource.Lesson.Title,
                resource.DownloadCount + resource.PreviewCount));
        }
        foreach (var asset in videos)
        {
            var mappedCourse = asset.LessonMappings
                .Select(mapping => mapping.Lesson.Section.Course)
                .FirstOrDefault();
            if (mappedCourse is null) continue;
            var authorizedMappings = asset.LessonMappings
                .Where(mapping => isAdmin ||
                    mapping.Lesson.Section.Course.InstructorUserId == userId ||
                    mapping.Lesson.Section.Course.Instructors.Any(instructor => instructor.InstructorUserId == userId))
                .ToList();
            if (authorizedMappings.Count == 0) continue;
            var mapping = authorizedMappings.First();
            var course = mapping.Lesson.Section.Course;
            items.Add(new MediaLibraryItem(
                $"video:{asset.Id}", "video", asset.Id, asset.Title,
                "Video", "video/*", asset.DurationSeconds.HasValue ? asset.DurationSeconds.Value * 1024L : 0,
                asset.UpdatedAtUtc, asset.Status.ToString(),
                null, asset.PlaybackUrl, asset.Subtitles.Count == 0 ? null : "Captured",
                asset.Transcripts.Count == 0 ? null : "Captured",
                course.Id, course.Title, mapping.Lesson.Id, mapping.Lesson.Title,
                authorizedMappings.Count));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(item =>
                item.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.CourseTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.LessonTitle.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(type))
        {
            items = items.Where(item =>
                item.Kind.Equals(type, StringComparison.OrdinalIgnoreCase) ||
                item.MediaType.Equals(type, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(status))
            items = items.Where(item => item.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();

        var total = items.Count;
        var paged = items
            .OrderByDescending(item => item.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Ok(new MediaLibraryPage(paged, total, page, pageSize));
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator") ||
            await userManager.IsInRoleAsync(user, "Administrator");

        var resources = await dbContext.EducationalResources.AsNoTracking()
            .Include(resource => resource.Lesson).ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course)
            .ThenInclude(course => course.Instructors)
            .ToListAsync(cancellationToken);
        resources = resources.Where(resource =>
            isAdmin ||
            resource.Lesson.Section.Course.InstructorUserId == userId ||
            resource.Lesson.Section.Course.Instructors.Any(instructor => instructor.InstructorUserId == userId)).ToList();

        var videoMappings = await dbContext.LessonVideoMappings.AsNoTracking()
            .Include(mapping => mapping.VideoAsset)
            .Include(mapping => mapping.Lesson).ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course)
            .ThenInclude(course => course.Instructors)
            .ToListAsync(cancellationToken);
        videoMappings = videoMappings.Where(mapping =>
            isAdmin ||
            mapping.Lesson.Section.Course.InstructorUserId == userId ||
            mapping.Lesson.Section.Course.Instructors.Any(instructor => instructor.InstructorUserId == userId)).ToList();

        var videoAssets = videoMappings.Select(mapping => mapping.VideoAsset).DistinctBy(asset => asset.Id).ToList();
        var totalStorageBytes = resources.Sum(resource => resource.FileSizeBytes);
        var processingCount = videoAssets.Count(asset =>
            asset.Status is VideoProcessingStatus.Created or VideoProcessingStatus.Uploading or VideoProcessingStatus.Processing);
        var failedCount = videoAssets.Count(asset => asset.Status == VideoProcessingStatus.Failed);
        var unusedCount = videoAssets.Count(asset =>
            !videoMappings.Any(mapping => mapping.VideoAssetId == asset.Id));
        unusedCount += resources.Count(resource => !resource.IsPreviewable && !resource.IsDownloadable);

        var recent = new List<MediaLibraryItem>();
        foreach (var resource in resources.OrderByDescending(resource => resource.UpdatedAtUtc).Take(8))
        {
            var course = resource.Lesson.Section.Course;
            recent.Add(new MediaLibraryItem(
                $"resource:{resource.Id}", "resource", resource.Id, resource.Title,
                resource.ResourceType.ToString(), resource.ContentType, resource.FileSizeBytes,
                resource.UpdatedAtUtc, resource.IsPreviewable ? "Ready" : "Inactive",
                resource.StorageKey, resource.FilePath, resource.Caption, resource.Transcript,
                course.Id, course.Title, resource.Lesson.Id, resource.Lesson.Title,
                resource.DownloadCount + resource.PreviewCount));
        }
        foreach (var asset in videoAssets.OrderByDescending(asset => asset.UpdatedAtUtc).Take(8))
        {
            var mapping = videoMappings.First(item => item.VideoAssetId == asset.Id);
            var course = mapping.Lesson.Section.Course;
            recent.Add(new MediaLibraryItem(
                $"video:{asset.Id}", "video", asset.Id, asset.Title,
                "Video", "video/*", asset.DurationSeconds.HasValue ? asset.DurationSeconds.Value * 1024L : 0,
                asset.UpdatedAtUtc, asset.Status.ToString(),
                null, asset.PlaybackUrl, null, null,
                course.Id, course.Title, mapping.Lesson.Id, mapping.Lesson.Title,
                videoMappings.Count(item => item.VideoAssetId == asset.Id)));
        }

        return Ok(new MediaLibraryDashboard(
            resources.Count + videoAssets.Count,
            videoAssets.Count,
            resources.Count(resource => resource.ResourceType == ResourceType.Audio),
            resources.Count(resource => resource.ResourceType == ResourceType.Image),
            resources.Count(resource => resource.ResourceType is ResourceType.Document or ResourceType.Presentation or ResourceType.Worksheet or ResourceType.StudyGuide or ResourceType.MedicalDiagram or ResourceType.Reference),
            processingCount,
            failedCount,
            unusedCount,
            totalStorageBytes,
            recent.OrderByDescending(item => item.UpdatedAtUtc).Take(12).ToList()));
    }

    [HttpPost("resources/{resourceId:guid}/attach/{lessonId:guid}")]
    public async Task<IActionResult> AttachResource(Guid resourceId, Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var source = await dbContext.EducationalResources
            .Include(resource => resource.Lesson).ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course).ThenInclude(course => course.Instructors)
            .FirstOrDefaultAsync(resource => resource.Id == resourceId, cancellationToken);
        var target = await dbContext.CourseLessons
            .Include(lesson => lesson.Section).ThenInclude(section => section.Course).ThenInclude(course => course.Instructors)
            .FirstOrDefaultAsync(lesson => lesson.Id == lessonId, cancellationToken);
        if (source is null || target is null) return NotFound();
        if (!await CanManageAsync(source.Lesson.Section.Course, userId) ||
            !await CanManageAsync(target.Section.Course, userId))
            return Forbid();
        if (!CanEdit(source.Lesson.Section.Course.Status) || !CanEdit(target.Section.Course.Status))
            return Conflict(new ProblemDetails { Status = 409, Title = "Media attachments can only be changed while courses are drafts or under revision." });
        var copy = new EducationalResource
        {
            Id = Guid.NewGuid(),
            LessonId = target.Id,
            Title = source.Title,
            Description = source.Description,
            FilePath = source.FilePath,
            StorageKey = source.StorageKey,
            OriginalFileName = source.OriginalFileName,
            ContentType = source.ContentType,
            FileSizeBytes = source.FileSizeBytes,
            ExternalUrl = source.ExternalUrl,
            ResourceType = source.ResourceType,
            AccessLevel = source.AccessLevel,
            IsDownloadable = source.IsDownloadable,
            IsPreviewable = source.IsPreviewable,
            SourceReference = source.SourceReference,
            Citation = source.Citation,
            Authors = source.Authors,
            PublicationYear = source.PublicationYear,
            Doi = source.Doi,
            Isbn = source.Isbn,
            Version = source.Version,
            VersionNumber = source.VersionNumber,
            Caption = source.Caption,
            AltText = source.AltText,
            ContentLanguage = source.ContentLanguage,
            Transcript = source.Transcript,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.EducationalResources.Add(copy);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { resourceId = copy.Id, lessonId = target.Id });
    }

    [HttpPost("videos/{assetId:guid}/attach/{lessonId:guid}")]
    public async Task<IActionResult> AttachVideo(Guid assetId, Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var asset = await dbContext.VideoAssets.FirstOrDefaultAsync(item => item.Id == assetId, cancellationToken);
        var lesson = await dbContext.CourseLessons
            .Include(item => item.Section).ThenInclude(section => section.Course).ThenInclude(course => course.Instructors)
            .FirstOrDefaultAsync(item => item.Id == lessonId, cancellationToken);
        if (asset is null || lesson is null) return NotFound();
        if (!await CanManageAsync(lesson.Section.Course, userId))
            return Forbid();
        if (!CanEdit(lesson.Section.Course.Status))
            return Conflict(new ProblemDetails { Status = 409, Title = "Video attachments can only be changed while the course is a draft or under revision." });
        if (await dbContext.LessonVideoMappings.AnyAsync(mapping =>
            mapping.LessonId == lessonId && mapping.VideoAssetId == assetId, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "This video is already attached to the lesson." });
        var position = await dbContext.LessonVideoMappings
            .Where(mapping => mapping.LessonId == lessonId)
            .MaxAsync(mapping => (int?)mapping.Position, cancellationToken) ?? -1;
        dbContext.LessonVideoMappings.Add(new LessonVideoMapping
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            VideoAssetId = assetId,
            Position = position + 1,
            IsPrimary = position < 0
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { assetId, lessonId });
    }

    [HttpDelete("videos/{assetId:guid}/attach/{lessonId:guid}")]
    public async Task<IActionResult> DetachVideo(Guid assetId, Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var mapping = await dbContext.LessonVideoMappings
            .Include(item => item.Lesson).ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course).ThenInclude(course => course.Instructors)
            .FirstOrDefaultAsync(item => item.VideoAssetId == assetId && item.LessonId == lessonId, cancellationToken);
        if (mapping is null) return NotFound();
        if (!await CanManageAsync(mapping.Lesson.Section.Course, userId)) return Forbid();
        if (!CanEdit(mapping.Lesson.Section.Course.Status))
            return Conflict(new ProblemDetails { Status = 409, Title = "Video attachments can only be changed while the course is a draft or under revision." });
        dbContext.LessonVideoMappings.Remove(mapping);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("usage/{kind}/{mediaId:guid}")]
    public async Task<IActionResult> GetUsage(string kind, Guid mediaId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (kind.Equals("resource", StringComparison.OrdinalIgnoreCase))
        {
            var resource = await dbContext.EducationalResources
                .Include(item => item.Lesson).ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course).ThenInclude(course => course.Instructors)
                .FirstOrDefaultAsync(item => item.Id == mediaId, cancellationToken);
            if (resource is null) return NotFound();
            if (!await CanManageAsync(resource.Lesson.Section.Course, userId)) return Forbid();
            return Ok(new[] { new MediaUsage(resource.Lesson.Section.Course.Id, resource.Lesson.Section.Course.Title,
                resource.Lesson.Id, resource.Lesson.Title, "resource") });
        }
        if (kind.Equals("video", StringComparison.OrdinalIgnoreCase))
        {
            var mappings = await dbContext.LessonVideoMappings
                .Include(item => item.Lesson).ThenInclude(lesson => lesson.Section).ThenInclude(section => section.Course).ThenInclude(course => course.Instructors)
                .Where(item => item.VideoAssetId == mediaId).ToListAsync(cancellationToken);
            if (mappings.Count == 0) return NotFound();
            var authorized = new List<LessonVideoMapping>();
            foreach (var mapping in mappings)
                if (await CanManageAsync(mapping.Lesson.Section.Course, userId)) authorized.Add(mapping);
            if (authorized.Count == 0) return Forbid();
            return Ok(authorized.Select(mapping => new MediaUsage(mapping.Lesson.Section.Course.Id,
                mapping.Lesson.Section.Course.Title, mapping.Lesson.Id, mapping.Lesson.Title, "video")));
        }
        return BadResult();
    }

    private IActionResult BadResult() => BadRequest(new ProblemDetails { Status = 400, Title = "Unknown media kind" });

    private async Task<bool> CanManageAsync(Course course, Guid userId)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return false;
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator") ||
            await userManager.IsInRoleAsync(user, "Administrator");
        return isAdmin || course.InstructorUserId == userId ||
            course.Instructors.Any(instructor => instructor.InstructorUserId == userId);
    }

    private static bool CanEdit(CourseStatus status) =>
        status is CourseStatus.Draft or CourseStatus.Rejected;

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record MediaLibraryItem(
        string Key, string Kind, Guid MediaId, string Title, string MediaType,
        string? ContentType, long SizeBytes, DateTimeOffset UpdatedAtUtc, string Status,
        string? StorageKey, string? PreviewUrl, string? CaptionStatus, string? TranscriptStatus,
        Guid CourseId, string CourseTitle, Guid LessonId, string LessonTitle, int UsageCount);

    public sealed record MediaLibraryPage(
        IReadOnlyCollection<MediaLibraryItem> Items, int Total, int Page, int PageSize);

    public sealed record MediaLibraryDashboard(
        int TotalMedia, int Videos, int Audio, int Images, int Documents,
        int Processing, int Failed, int Unused, long StorageBytes,
        IReadOnlyCollection<MediaLibraryItem> Recent);

    public sealed record MediaUsage(Guid CourseId, string CourseTitle, Guid LessonId, string LessonTitle, string Kind);
}
