namespace AlphaMedicalAcademy.Server.Data;

public enum VideoProviderType { Mux, CloudflareStream, BunnyStream }
public enum VideoProcessingStatus { Created, Uploading, Processing, Ready, Failed, Deleted }

public sealed class VideoAsset
{
    public Guid Id { get; set; }
    public VideoProviderType Provider { get; set; }
    public string ProviderAssetId { get; set; } = string.Empty;
    public string? ProviderUploadId { get; set; }
    public string? PlaybackId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? PlaybackUrl { get; set; }
    public VideoProcessingStatus Status { get; set; } = VideoProcessingStatus.Created;
    public int? DurationSeconds { get; set; }
    public string? ProcessingError { get; set; }
    public string? RawMetadataJson { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<LessonVideoMapping> LessonMappings { get; set; } = new List<LessonVideoMapping>();
    public ICollection<VideoSubtitle> Subtitles { get; set; } = new List<VideoSubtitle>();
    public ICollection<VideoTranscript> Transcripts { get; set; } = new List<VideoTranscript>();
    public ICollection<VideoUpload> Uploads { get; set; } = new List<VideoUpload>();
}

public sealed class VideoUpload
{
    public Guid Id { get; set; }
    public Guid VideoAssetId { get; set; }
    public string ProviderUploadId { get; set; } = string.Empty;
    public string? DirectUploadUrl { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAtUtc { get; set; }
    public string? UploadHeadersJson { get; set; }
    public VideoAsset VideoAsset { get; set; } = null!;
}

public sealed class LessonVideoMapping
{
    public Guid Id { get; set; }
    public Guid LessonId { get; set; }
    public Guid VideoAssetId { get; set; }
    public int Position { get; set; }
    public bool IsPrimary { get; set; }
    public CourseLesson Lesson { get; set; } = null!;
    public VideoAsset VideoAsset { get; set; } = null!;
}

public sealed class VideoSubtitle
{
    public Guid Id { get; set; }
    public Guid VideoAssetId { get; set; }
    public string LanguageCode { get; set; } = "en";
    public string Label { get; set; } = "English";
    public string Url { get; set; } = string.Empty;
    public string? Content { get; set; }
    public bool IsDefault { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public VideoAsset VideoAsset { get; set; } = null!;
}

public sealed class VideoTranscript
{
    public Guid Id { get; set; }
    public Guid VideoAssetId { get; set; }
    public string LanguageCode { get; set; } = "en";
    public string Label { get; set; } = "English";
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public VideoAsset VideoAsset { get; set; } = null!;
}

public sealed class VideoPlaybackSession
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid VideoAssetId { get; set; }
    public Guid? LessonId { get; set; }
    public string? SignedPlaybackReference { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public ApplicationUser Student { get; set; } = null!;
    public VideoAsset VideoAsset { get; set; } = null!;
}

public sealed class VideoBookmark
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid VideoAssetId { get; set; }
    public Guid? LessonId { get; set; }
    public int PositionSeconds { get; set; }
    public string? Label { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class VideoProcessingEvent
{
    public Guid Id { get; set; }
    public VideoProviderType Provider { get; set; }
    public string ProviderEventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string? ProviderAssetId { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public bool Processed { get; set; }
    public string? ProcessingError { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
