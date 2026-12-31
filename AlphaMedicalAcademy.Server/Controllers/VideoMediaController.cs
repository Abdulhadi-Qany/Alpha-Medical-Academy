using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Media;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Learning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
public sealed class VideoMediaController(ApplicationDbContext dbContext, VideoProviderFactory providerFactory,
    IOptions<VideoProviderOptions> providerOptions, ILearningEligibilityService eligibility,
    IWebHostEnvironment env) : ControllerBase
{
    [HttpPost("api/v1/admin/catalog/courses/{courseId:guid}/sections/{sectionId:guid}/lessons/{lessonId:guid}/video/uploads")]
    [Authorize(Policy = PermissionCatalog.CoursesManage)]
    public async Task<IActionResult> CreateUpload(Guid courseId, Guid sectionId, Guid lessonId,
        CreateUploadRequest request, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId,
                cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (lesson.Section.Course.IsEditLocked || lesson.Section.Course.Status is CourseStatus.Published or CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Video uploads can only be changed while the course is a draft or has been rejected for revision." });

        var provider = providerFactory.Get(request.Provider);
        if (!providerFactory.IsProviderConfigured(request.Provider) && request.Provider != VideoProviderType.Mux)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = $"Video provider {request.Provider} is not configured. Configure VideoProviders:{request.Provider} in appsettings.json or use LocalDev for development." });

        var upload = await provider.CreateUploadAsync(request.Title, request.Description, cancellationToken);
        var asset = new VideoAsset
        {
            Id = Guid.NewGuid(), Provider = request.Provider, ProviderAssetId = upload.ProviderAssetId,
            ProviderUploadId = upload.ProviderUploadId, PlaybackId = upload.PlaybackId,
            Title = request.Title.Trim(), Description = NormalizeOptional(request.Description),
            Status = VideoProcessingStatus.Uploading, PlaybackUrl = null
        };
        dbContext.VideoAssets.Add(asset);
        await dbContext.SaveChangesAsync(cancellationToken);

        var mapping = new LessonVideoMapping
        {
            Id = Guid.NewGuid(), LessonId = lessonId, VideoAssetId = asset.Id,
            Position = 0, IsPrimary = true
        };
        if (await dbContext.LessonVideoMappings.AnyAsync(item => item.LessonId == lessonId && item.IsPrimary, cancellationToken))
        {
            var existingPrimary = await dbContext.LessonVideoMappings.Where(item => item.LessonId == lessonId && item.IsPrimary).ToListAsync(cancellationToken);
            foreach (var item in existingPrimary) item.IsPrimary = false;
        }
        dbContext.LessonVideoMappings.Add(mapping);
        dbContext.VideoUploads.Add(new VideoUpload
        {
            Id = Guid.NewGuid(), VideoAssetId = asset.Id, ProviderUploadId = upload.ProviderUploadId,
            DirectUploadUrl = upload.UploadUrl, ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(2),
            UploadHeadersJson = upload.UploadHeaders is null ? null : JsonSerializer.Serialize(upload.UploadHeaders)
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new VideoUploadResponse(asset.Id, upload.ProviderUploadId, upload.UploadUrl,
            upload.UploadHeaders, asset.Status.ToString(), DateTimeOffset.UtcNow.AddHours(2)));
    }

    [HttpPost("api/v1/admin/catalog/courses/{courseId:guid}/sections/{sectionId:guid}/lessons/{lessonId:guid}/video/{assetId:guid}/refresh")]
    [Authorize(Policy = PermissionCatalog.CoursesManage)]
    public async Task<IActionResult> RefreshStatus(Guid courseId, Guid sectionId, Guid lessonId, Guid assetId,
        CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId,
                cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        var asset = await dbContext.VideoAssets.SingleOrDefaultAsync(item => item.Id == assetId,
            cancellationToken);
        if (asset is null || !await dbContext.LessonVideoMappings.AnyAsync(item => item.LessonId == lessonId && item.VideoAssetId == assetId,
            cancellationToken)) return NotFound();

        if (!providerFactory.IsProviderConfigured(asset.Provider) && asset.Provider != VideoProviderType.Mux)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = $"Video provider {asset.Provider} is not configured." });

        var status = await providerFactory.Get(asset.Provider).GetAssetStatusAsync(asset.ProviderAssetId, cancellationToken);
        asset.Status = status.Status;
        asset.PlaybackId = status.PlaybackId ?? asset.PlaybackId;
        asset.PlaybackUrl = status.PlaybackUrl ?? asset.PlaybackUrl;
        asset.ThumbnailUrl = status.ThumbnailUrl ?? asset.ThumbnailUrl;
        asset.DurationSeconds = status.DurationSeconds ?? asset.DurationSeconds;
        asset.ProcessingError = status.Error;
        asset.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToAssetResponse(asset));
    }

    [HttpGet("api/v1/admin/catalog/courses/{courseId:guid}/sections/{sectionId:guid}/lessons/{lessonId:guid}/video")]
    [Authorize(Policy = PermissionCatalog.CoursesManage)]
    public async Task<IActionResult> GetManagedVideo(Guid courseId, Guid sectionId, Guid lessonId,
        CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .AsNoTracking().SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId,
                cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        var asset = await dbContext.LessonVideoMappings.AsNoTracking()
            .Where(mapping => mapping.LessonId == lessonId && mapping.IsPrimary)
            .Select(mapping => mapping.VideoAsset).SingleOrDefaultAsync(cancellationToken);
        return asset is null ? NoContent() : Ok(ToAssetResponse(asset));
    }

    [HttpDelete("api/v1/admin/catalog/courses/{courseId:guid}/sections/{sectionId:guid}/lessons/{lessonId:guid}/video/{assetId:guid}")]
    [Authorize(Policy = PermissionCatalog.CoursesManage)]
    public async Task<IActionResult> DeleteVideo(Guid courseId, Guid sectionId, Guid lessonId, Guid assetId,
        CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId,
                cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (lesson.Section.Course.IsEditLocked || lesson.Section.Course.Status is CourseStatus.Published or CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Video assets can only be deleted while the course is a draft or has been rejected for revision." });
        var mapping = await dbContext.LessonVideoMappings.Include(item => item.VideoAsset)
            .SingleOrDefaultAsync(item => item.LessonId == lessonId && item.VideoAssetId == assetId, cancellationToken);
        if (mapping is null) return NotFound();
        if (providerFactory.IsProviderConfigured(mapping.VideoAsset.Provider))
            await providerFactory.Get(mapping.VideoAsset.Provider).DeleteAssetAsync(mapping.VideoAsset.ProviderAssetId, cancellationToken);
        dbContext.LessonVideoMappings.Remove(mapping);
        dbContext.VideoAssets.Remove(mapping.VideoAsset);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("api/v1/admin/catalog/courses/{courseId:guid}/sections/{sectionId:guid}/lessons/{lessonId:guid}/video/{assetId:guid}/subtitles/{languageCode}")]
    [Authorize(Policy = PermissionCatalog.CoursesManage)]
    public async Task<IActionResult> SaveSubtitle(Guid courseId, Guid sectionId, Guid lessonId, Guid assetId,
        string languageCode, SaveSubtitleRequest request, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId,
                cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (!await dbContext.LessonVideoMappings.AnyAsync(item => item.LessonId == lessonId && item.VideoAssetId == assetId,
            cancellationToken)) return NotFound();
        var code = NormalizeLanguage(languageCode);
        var subtitle = await dbContext.VideoSubtitles.SingleOrDefaultAsync(item => item.VideoAssetId == assetId && item.LanguageCode == code,
            cancellationToken);
        if (subtitle is null)
        {
            subtitle = new VideoSubtitle { Id = Guid.NewGuid(), VideoAssetId = assetId, LanguageCode = code }; dbContext.VideoSubtitles.Add(subtitle);
        }
        subtitle.Label = request.Label.Trim();
        subtitle.Url = NormalizeOptional(request.Url) ?? string.Empty;
        subtitle.Content = NormalizeOptional(request.Content);
        subtitle.IsDefault = request.IsDefault;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new SubtitleResponse(subtitle.Id, subtitle.LanguageCode, subtitle.Label,
            subtitle.Url, subtitle.IsDefault));
    }

    [HttpPut("api/v1/admin/catalog/courses/{courseId:guid}/sections/{sectionId:guid}/lessons/{lessonId:guid}/video/{assetId:guid}/transcript")]
    [Authorize(Policy = PermissionCatalog.CoursesManage)]
    public async Task<IActionResult> SaveTranscript(Guid courseId, Guid sectionId, Guid lessonId, Guid assetId,
        SaveTranscriptRequest request, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.Include(item => item.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(item => item.Id == lessonId && item.SectionId == sectionId && item.Section.CourseId == courseId,
                cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (!await dbContext.LessonVideoMappings.AnyAsync(item => item.LessonId == lessonId && item.VideoAssetId == assetId,
            cancellationToken)) return NotFound();
        var code = NormalizeLanguage(request.LanguageCode);
        var transcript = await dbContext.VideoTranscripts.SingleOrDefaultAsync(item => item.VideoAssetId == assetId && item.LanguageCode == code,
            cancellationToken);
        if (transcript is null)
        {
            transcript = new VideoTranscript { Id = Guid.NewGuid(), VideoAssetId = assetId, LanguageCode = code }; dbContext.VideoTranscripts.Add(transcript);
        }
        transcript.Label = request.Label.Trim(); transcript.Content = request.Content.Trim(); transcript.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new TranscriptResponse(transcript.Id, transcript.LanguageCode, transcript.Label, transcript.Content));
    }

[HttpGet("api/v1/learning/lessons/{lessonId:guid}/video")]
    [Authorize]
    public async Task<IActionResult> GetPlayback(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var mapping = await dbContext.LessonVideoMappings.AsNoTracking()
            .Include(item => item.VideoAsset).Include(item => item.Lesson).ThenInclude(lesson => lesson.Section)
            .SingleOrDefaultAsync(item => item.LessonId == lessonId && item.IsPrimary, cancellationToken);
        if (mapping is null) return NotFound();
        var courseId = mapping.Lesson.Section.CourseId;
        var result = await eligibility.CheckContentAccessAsync(studentId, courseId, cancellationToken);
        if (!result.CanAccessContent) return NotFound();
        if (mapping.VideoAsset.Status != VideoProcessingStatus.Ready)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This video is still processing.", Detail = mapping.VideoAsset.ProcessingError });

        var provider = providerFactory.Get(mapping.VideoAsset.Provider);
        var playback = await provider.GetPlaybackInformationAsync(mapping.VideoAsset.ProviderAssetId,
            mapping.VideoAsset.PlaybackId, studentId, cancellationToken);
        var token = await provider.GenerateSecurePlaybackTokenAsync(mapping.VideoAsset.ProviderAssetId,
            mapping.VideoAsset.PlaybackId, TimeSpan.FromMinutes(30), cancellationToken);
        var progress = await dbContext.LessonProgress.AsNoTracking()
            .Where(item => item.StudentUserId == studentId && item.LessonId == lessonId)
            .Select(item => new ResumeResponse(item.LastPositionSeconds, item.TotalDurationSeconds,
                item.WatchedPercent, item.LastPlaybackAtUtc)).FirstOrDefaultAsync(cancellationToken);
        var subtitles = await dbContext.VideoSubtitles.AsNoTracking().Where(item => item.VideoAssetId == mapping.VideoAssetId)
            .Select(item => new SubtitleResponse(item.Id, item.LanguageCode, item.Label, item.Url, item.IsDefault,
                item.Content)).ToArrayAsync(cancellationToken);
        var transcripts = await dbContext.VideoTranscripts.AsNoTracking().Where(item => item.VideoAssetId == mapping.VideoAssetId)
            .Select(item => new TranscriptResponse(item.Id, item.LanguageCode, item.Label, item.Content)).ToArrayAsync(cancellationToken);

        var expires = DateTimeOffset.UtcNow.AddMinutes(30);
        dbContext.VideoPlaybackSessions.Add(new VideoPlaybackSession
        {
            Id = Guid.NewGuid(), StudentUserId = studentId, VideoAssetId = mapping.VideoAssetId,
            LessonId = lessonId, SignedPlaybackReference = token, IssuedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = expires
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new PlaybackResponse(mapping.VideoAsset.Id, playback.PlaybackUrl, token, expires,
            mapping.VideoAsset.DurationSeconds, mapping.VideoAsset.ThumbnailUrl, progress, subtitles, transcripts));
    }

    [HttpPost("api/v1/learning/lessons/{lessonId:guid}/video/token/renew")]
    [Authorize]
    public async Task<IActionResult> RenewPlaybackToken(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var mapping = await dbContext.LessonVideoMappings.AsNoTracking()
            .Include(item => item.VideoAsset).Include(item => item.Lesson).ThenInclude(lesson => lesson.Section)
            .SingleOrDefaultAsync(item => item.LessonId == lessonId && item.IsPrimary, cancellationToken);
        if (mapping is null) return NotFound();
        var courseId = mapping.Lesson.Section.CourseId;
        var result = await eligibility.CheckContentAccessAsync(studentId, courseId, cancellationToken);
        if (!result.CanAccessContent) return NotFound();
        if (mapping.VideoAsset.Status != VideoProcessingStatus.Ready)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This video is still processing." });

        var provider = providerFactory.Get(mapping.VideoAsset.Provider);
        var token = await provider.GenerateSecurePlaybackTokenAsync(mapping.VideoAsset.ProviderAssetId,
            mapping.VideoAsset.PlaybackId, TimeSpan.FromMinutes(30), cancellationToken);
        
        var expires = DateTimeOffset.UtcNow.AddMinutes(30);
        var session = await dbContext.VideoPlaybackSessions
            .Where(s => s.StudentUserId == studentId && s.VideoAssetId == mapping.VideoAssetId && s.LessonId == lessonId)
            .OrderByDescending(s => s.IssuedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        
        if (session is not null)
        {
            session.SignedPlaybackReference = token;
            session.ExpiresAtUtc = expires;
        }
        else
        {
            dbContext.VideoPlaybackSessions.Add(new VideoPlaybackSession
            {
                Id = Guid.NewGuid(), StudentUserId = studentId, VideoAssetId = mapping.VideoAssetId,
                LessonId = lessonId, SignedPlaybackReference = token, IssuedAtUtc = DateTimeOffset.UtcNow,
                ExpiresAtUtc = expires
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { token, expires });
    }

    [HttpPost("api/v1/learning/lessons/{lessonId:guid}/video/progress")]
    [Authorize]
    public async Task<IActionResult> SaveProgress(Guid lessonId, SaveVideoProgressRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (request.PositionSeconds is < 0 or > 432000 || request.DurationSeconds is < 1 or > 432000)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Invalid playback position or duration." });
        var mapping = await dbContext.LessonVideoMappings.AsNoTracking()
            .Include(item => item.Lesson).ThenInclude(lesson => lesson.Section)
            .SingleOrDefaultAsync(item => item.LessonId == lessonId && item.IsPrimary, cancellationToken);
        if (mapping is null) return NotFound();
        var courseId = mapping.Lesson.Section.CourseId;
        var result = await eligibility.CheckContentAccessAsync(studentId, courseId, cancellationToken);
        if (!result.CanAccessContent) return NotFound();

        var duration = request.DurationSeconds;
        var position = Math.Min(request.PositionSeconds, duration);
        var percent = Math.Round(Math.Clamp(position * 100d / duration, 0d, 100d), 2);
        var completionPercent = Math.Clamp(providerOptions.Value.LessonCompletionPercent, 1, 100);
        var completed = request.Completed || percent >= completionPercent;
        var progress = await dbContext.LessonProgress.SingleOrDefaultAsync(item => item.StudentUserId == studentId && item.LessonId == lessonId,
            cancellationToken);
        if (progress is null)
        {
            progress = new LessonProgress { Id = Guid.NewGuid(), StudentUserId = studentId, LessonId = lessonId };
            dbContext.LessonProgress.Add(progress);
        }
        progress.VideoAssetId = mapping.VideoAssetId;
        progress.LastPositionSeconds = position;
        progress.TotalDurationSeconds = duration;
        progress.WatchedPercent = percent;
        progress.LastPlaybackAtUtc = DateTimeOffset.UtcNow;
        progress.LastAccessedAtUtc = DateTimeOffset.UtcNow;
        progress.AccessCount++;
        if (completed) 
        {
            progress.CompletedAtUtc = progress.CompletedAtUtc == default ? progress.LastPlaybackAtUtc.Value : progress.CompletedAtUtc;
            if (progress.TotalWatchTimeSeconds < duration)
                progress.TotalWatchTimeSeconds = duration;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new SavedProgressResponse(position, duration, percent, completed));
    }

    [HttpPost("api/v1/webhooks/video/{provider}")]
    [AllowAnonymous]
    [DisableRequestSizeLimit]
    public async Task<IActionResult> ProcessWebhook(string provider, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<VideoProviderType>(provider, true, out var providerType)) return NotFound();
        Request.EnableBuffering();
        using var reader = new StreamReader(Request.Body, leaveOpen: true);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var providerService = providerFactory.Get(providerType);
        if (!await providerService.ValidateWebhookAsync(Request, body, cancellationToken))
            return Unauthorized();

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        string eventId;
        string eventType;
        string? assetId;
        if (providerType == VideoProviderType.Mux)
        {
            eventId = root.TryGetProperty("id", out var id) ? id.GetString() ?? Guid.NewGuid().ToString() : Guid.NewGuid().ToString();
            eventType = root.TryGetProperty("type", out var type) ? type.GetString() ?? "unknown" : "unknown";
            assetId = root.TryGetProperty("data", out var data) && data.TryGetProperty("asset_id", out var asset)
                ? asset.GetString() : null;
        }
        else
        {
            eventId = root.TryGetProperty("id", out var id) ? id.GetString() ?? Guid.NewGuid().ToString()
                : root.TryGetProperty("uid", out var uidValue) ? uidValue.GetString() ?? Guid.NewGuid().ToString() : Guid.NewGuid().ToString();
            eventType = root.TryGetProperty("type", out var type) ? type.GetString() ?? "unknown"
                : root.TryGetProperty("status", out var status) ? $"asset.status.{status.GetRawText()}" : "unknown";
            assetId = root.TryGetProperty("uid", out var uidAsset) ? uidAsset.GetString()
                : root.TryGetProperty("guid", out var guidAsset) ? guidAsset.GetString() : null;
        }

        if (await dbContext.VideoProcessingEvents.AnyAsync(item => item.Provider == providerType && item.ProviderEventId == eventId,
            cancellationToken)) return Ok(new { received = true, duplicate = true });
        var processingEvent = new VideoProcessingEvent
        {
            Id = Guid.NewGuid(), Provider = providerType, ProviderEventId = eventId, EventType = eventType,
            ProviderAssetId = assetId, PayloadJson = body, ReceivedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.VideoProcessingEvents.Add(processingEvent);

        if (!string.IsNullOrWhiteSpace(assetId))
        {
            var asset = await dbContext.VideoAssets.SingleOrDefaultAsync(item => item.Provider == providerType && item.ProviderAssetId == assetId,
                cancellationToken);
            if (asset is not null)
            {
                if (eventType.Contains("deleted", StringComparison.OrdinalIgnoreCase) || eventType.Contains("asset.deleted", StringComparison.OrdinalIgnoreCase))
                    asset.Status = VideoProcessingStatus.Deleted;
                else if (eventType.Contains("failed", StringComparison.OrdinalIgnoreCase) || eventType.Contains("errored", StringComparison.OrdinalIgnoreCase))
                    asset.Status = VideoProcessingStatus.Failed;
                else if (eventType.Contains("ready", StringComparison.OrdinalIgnoreCase) || eventType.Contains("completed", StringComparison.OrdinalIgnoreCase))
                {
                    var status = await providerService.GetAssetStatusAsync(assetId, cancellationToken);
                    asset.Status = status.Status; asset.PlaybackId = status.PlaybackId ?? asset.PlaybackId;
                    asset.PlaybackUrl = status.PlaybackUrl ?? asset.PlaybackUrl; asset.ThumbnailUrl = status.ThumbnailUrl ?? asset.ThumbnailUrl;
                    asset.DurationSeconds = status.DurationSeconds ?? asset.DurationSeconds; asset.ProcessingError = status.Error;
                }
                else if (eventType.Contains("processing", StringComparison.OrdinalIgnoreCase) || eventType.Contains("preparing", StringComparison.OrdinalIgnoreCase))
                    asset.Status = VideoProcessingStatus.Processing;
                asset.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }
        }
        processingEvent.Processed = true;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { received = true, duplicate = false });
    }

    // Local development endpoints - only available when using LocalVideoProvider
    [HttpPost("api/v1/local/video/upload/{uploadId}")]
    [Authorize]
    [DisableRequestSizeLimit]
    public async Task<IActionResult> LocalVideoUpload(string uploadId, CancellationToken cancellationToken)
    {
        if (!env.IsDevelopment())
            return NotFound();
        if (!Guid.TryParseExact(uploadId, "N", out _))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The upload identifier is invalid." });
        if (!providerFactory.IsProviderConfigured(VideoProviderType.Mux) && providerFactory.GetDefault().ProviderType != VideoProviderType.Mux)
        {
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Local video upload is only available in development mode with LocalVideoProvider." });
        }

        var options = providerOptions.Value;
        var storagePath = Path.Combine(env.ContentRootPath, options.LocalDev.StoragePath);
        Directory.CreateDirectory(storagePath);
        
        var filePath = Path.Combine(storagePath, $"{uploadId}.mp4");
        using var fileStream = System.IO.File.Create(filePath);
        await Request.Body.CopyToAsync(fileStream, cancellationToken);
        
        return Ok(new { uploadId, filePath, status = "uploaded" });
    }

    [HttpGet("api/v1/local/video/playback/{assetId}.m3u8")]
    [AllowAnonymous]
    public async Task<IActionResult> LocalVideoPlayback(string assetId, CancellationToken cancellationToken)
    {
        var options = providerOptions.Value;
        var storagePath = Path.Combine(env.ContentRootPath, options.LocalDev.StoragePath);
        var filePath = Path.Combine(storagePath, $"{assetId}.mp4");
        
        if (!System.IO.File.Exists(filePath))
            return NotFound();

        // Serve a simple HLS manifest pointing to the MP4 file
        var manifest = $"""
#EXTM3U
#EXT-X-VERSION:3
#EXT-X-TARGETDURATION:10
#EXT-X-MEDIA-SEQUENCE:0
#EXTINF:10.0,
{Request.Scheme}://{Request.Host}/api/v1/local/video/segment/{assetId}/0.ts
#EXT-X-ENDLIST
""";
        
        Response.ContentType = "application/vnd.apple.mpegurl";
        return Content(manifest);
    }

    [HttpGet("api/v1/local/video/segment/{assetId}/{segment:int}.ts")]
    [AllowAnonymous]
    public async Task<IActionResult> LocalVideoSegment(string assetId, int segment, CancellationToken cancellationToken)
    {
        var options = providerOptions.Value;
        var storagePath = Path.Combine(env.ContentRootPath, options.LocalDev.StoragePath);
        var filePath = Path.Combine(storagePath, $"{assetId}.mp4");
        
        if (!System.IO.File.Exists(filePath))
            return NotFound();

        // For local development, serve the MP4 file directly (simplified)
        var fileInfo = new FileInfo(filePath);
        return PhysicalFile(filePath, "video/mp2t", enableRangeProcessing: true);
    }

    [HttpGet("api/v1/local/video/thumbnail/{assetId}.jpg")]
    [AllowAnonymous]
    public async Task<IActionResult> LocalVideoThumbnail(string assetId, CancellationToken cancellationToken)
    {
        var options = providerOptions.Value;
        var storagePath = Path.Combine(env.ContentRootPath, options.LocalDev.StoragePath);
        var thumbPath = Path.Combine(storagePath, $"{assetId}.jpg");
        
        if (!System.IO.File.Exists(thumbPath))
        {
            // Return a placeholder
            return NotFound();
        }

        return PhysicalFile(thumbPath, "image/jpeg");
    }

    [HttpGet("api/v1/admin/video/providers/status")]
    [Authorize(Policy = PermissionCatalog.CoursesManage)]
    public IActionResult GetProviderStatus()
    {
        var availableProviders = new List<ProviderConfigResponse>();
        foreach (var providerType in Enum.GetValues<VideoProviderType>())
        {
            if (providerType == VideoProviderType.Mux) continue; // Mux is the default
            var configured = providerFactory.IsProviderConfigured(providerType);
            var requiresConfig = providerType switch
            {
                VideoProviderType.Mux => new[] { "TokenId", "TokenSecret" },
                VideoProviderType.CloudflareStream => new[] { "AccountId", "ApiToken" },
                VideoProviderType.BunnyStream => new[] { "LibraryId", "ApiKey" },
                _ => Array.Empty<string>()
            };
            availableProviders.Add(new ProviderConfigResponse(providerType.ToString(), configured, requiresConfig));
        }
        return Ok(availableProviders);
    }

    private bool CanManageCourse(Course course) =>
        User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)
        || (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId)
            && course.InstructorUserId == userId);

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeLanguage(string value)
    {
        var code = value.Trim().ToLowerInvariant();
        return code is "en" or "da" or "ps" or "prs" ? code : (code.Length > 10 ? code[..10] : code);
    }

    private static AssetResponse ToAssetResponse(VideoAsset asset) => new(asset.Id, asset.Provider.ToString(),
        asset.ProviderAssetId, asset.PlaybackId, asset.Title, asset.Description, asset.ThumbnailUrl,
        asset.PlaybackUrl, asset.Status.ToString(), asset.DurationSeconds, asset.ProcessingError,
        asset.CreatedAtUtc, asset.UpdatedAtUtc);

    public sealed record CreateUploadRequest([Required, StringLength(180, MinimumLength = 2)] string Title,
        [StringLength(5000)] string? Description, VideoProviderType Provider);
    public sealed record VideoUploadResponse(Guid AssetId, string ProviderUploadId, string UploadUrl,
        IReadOnlyDictionary<string, string>? UploadHeaders, string Status, DateTimeOffset ExpiresAtUtc);
    public sealed record AssetResponse(Guid Id, string Provider, string ProviderAssetId, string? PlaybackId,
        string Title, string? Description, string? ThumbnailUrl, string? PlaybackUrl, string Status,
        int? DurationSeconds, string? ProcessingError, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
    public sealed record SaveSubtitleRequest([Required, StringLength(100, MinimumLength = 1)] string Label,
        [StringLength(2048)] string? Url, [StringLength(200000)] string? Content, bool IsDefault);
    public sealed record SubtitleResponse(Guid Id, string LanguageCode, string Label, string Url, bool IsDefault,
        string? Content = null);
    public sealed record SaveTranscriptRequest([Required, RegularExpression("^(en|da|ps|prs)$", ErrorMessage="LanguageCode must be en, da, ps, or prs.")] string LanguageCode,
        [Required, StringLength(100, MinimumLength = 1)] string Label, [Required, StringLength(200000, MinimumLength = 1)] string Content);
    public sealed record TranscriptResponse(Guid Id, string LanguageCode, string Label, string Content);
    public sealed record SaveVideoProgressRequest(double PositionSeconds, int DurationSeconds, bool Completed);
    public sealed record ResumeResponse(double LastPositionSeconds, int? TotalDurationSeconds,
        double WatchedPercent, DateTimeOffset? LastPlaybackAtUtc);
    public sealed record SavedProgressResponse(double PositionSeconds, int DurationSeconds,
        double WatchedPercent, bool Completed);
    public sealed record PlaybackResponse(Guid AssetId, string? PlaybackUrl, string? SignedPlaybackReference,
        DateTimeOffset ExpiresAtUtc, int? DurationSeconds, string? ThumbnailUrl, ResumeResponse? Resume,
        IReadOnlyCollection<SubtitleResponse> Subtitles, IReadOnlyCollection<TranscriptResponse> Transcripts);
    public sealed record ProviderConfigResponse(string Provider, bool Configured, string[] RequiresConfig);
}