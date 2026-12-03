using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Media;

public sealed record CreateVideoUploadResult(string ProviderAssetId, string ProviderUploadId, string UploadUrl,
    string? PlaybackId, IReadOnlyDictionary<string, string>? UploadHeaders);

public sealed record VideoAssetStatusResult(VideoProcessingStatus Status, string? PlaybackId,
    string? PlaybackUrl, string? ThumbnailUrl, int? DurationSeconds, string? Error);

public sealed record PlaybackInformationResult(string? PlaybackUrl, string? SignedReference,
    IReadOnlyCollection<VideoSubtitleResult> Subtitles);

public sealed record VideoSubtitleResult(string LanguageCode, string Label, string Url, bool IsDefault);

public interface IVideoProvider
{
    VideoProviderType ProviderType { get; }
    Task<CreateVideoUploadResult> CreateUploadAsync(string title, string? description,
        CancellationToken cancellationToken);
    Task<VideoAssetStatusResult> GetAssetStatusAsync(string providerAssetId,
        CancellationToken cancellationToken);
    Task<PlaybackInformationResult> GetPlaybackInformationAsync(string providerAssetId,
        string? playbackId, Guid studentId, CancellationToken cancellationToken);
    Task<string?> GenerateSecurePlaybackTokenAsync(string providerAssetId, string? playbackId,
        TimeSpan lifetime, CancellationToken cancellationToken);
    Task DeleteAssetAsync(string providerAssetId, CancellationToken cancellationToken);
    Task<bool> ValidateWebhookAsync(HttpRequest request, string rawBody, CancellationToken cancellationToken);
}

public sealed class VideoProviderOptions
{
    public const string SectionName = "VideoProviders";
    public int LessonCompletionPercent { get; set; } = 90;
    public VideoProviderType DefaultProvider { get; set; } = VideoProviderType.Mux;
    public MuxOptions Mux { get; set; } = new();
    public CloudflareStreamOptions CloudflareStream { get; set; } = new();
    public BunnyStreamOptions BunnyStream { get; set; } = new();
    public LocalDevOptions LocalDev { get; set; } = new();
}

public sealed class LocalDevOptions
{
    public string StoragePath { get; set; } = "LocalVideoStorage";
    public int MaxFileSizeMB { get; set; } = 500;
    public string AllowedExtensions { get; set; } = ".mp4,.webm,.mov,.mkv";
}

public sealed class MuxOptions
{
    public string TokenId { get; set; } = string.Empty;
    public string TokenSecret { get; set; } = string.Empty;
    public string SigningKeyId { get; set; } = string.Empty;
    public string SigningPrivateKey { get; set; } = string.Empty;
    public string WebhookSigningSecret { get; set; } = string.Empty;
}

public sealed class CloudflareStreamOptions
{
    public string AccountId { get; set; } = string.Empty;
    public string ApiToken { get; set; } = string.Empty;
    public string CustomerSubdomain { get; set; } = string.Empty;
    public string WebhookSigningSecret { get; set; } = string.Empty;
}

public sealed class BunnyStreamOptions
{
    public string LibraryId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string CdnHostname { get; set; } = string.Empty;
    public string WebhookSigningSecret { get; set; } = string.Empty;
}
