namespace AlphaMedicalAcademy.Server.Services.Storage;

public enum StorageProviderType
{
    Local,
    AzureBlob,
    S3
}

public sealed record StorageOptions
{
    public StorageProviderType Provider { get; init; } = StorageProviderType.Local;
    public string LocalRootPath { get; init; } = string.Empty;
    public string LocalPublicUrlPrefix { get; init; } = "/resources";
    public AzureBlobOptions AzureBlob { get; init; } = new();
    public S3Options S3 { get; init; } = new();
    public long MaxFileSizeBytes { get; init; } = 50 * 1024 * 1024;
    public string[] AllowedMimeTypes { get; init; } =
    [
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
    ];
    public bool EnableSignedUrls { get; init; } = true;
    public TimeSpan SignedUrlExpiry { get; init; } = TimeSpan.FromHours(1);
}

public sealed record AzureBlobOptions
{
    public string ConnectionString { get; init; } = string.Empty;
    public string ContainerName { get; init; } = "resources";
    public string? CdnUrl { get; init; }
    public bool EnableSignedUrls { get; init; } = true;
    public TimeSpan SignedUrlExpiry { get; init; } = TimeSpan.FromHours(1);
}

public sealed record S3Options
{
    public string AccessKey { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
    public string Region { get; init; } = "us-east-1";
    public string BucketName { get; init; } = "alpha-medical-resources";
    public string? EndpointUrl { get; init; }
    public string? CdnUrl { get; init; }
    public bool EnableSignedUrls { get; init; } = true;
    public TimeSpan SignedUrlExpiry { get; init; } = TimeSpan.FromHours(1);
}

public sealed record UploadResult
{
    public required string StorageKey { get; init; }
    public required string PublicUrl { get; init; }
    public required long FileSizeBytes { get; init; }
    public required string ContentType { get; init; }
    public string? SignedDownloadUrl { get; init; }
    public DateTimeOffset? SignedUrlExpiresAt { get; init; }
}

public sealed record DownloadInfo
{
    public required Stream Content { get; init; }
    public required string ContentType { get; init; }
    public required string FileName { get; init; }
    public required long FileSizeBytes { get; init; }
    public DateTimeOffset? LastModified { get; init; }
    public string? ETag { get; init; }
}

public sealed record SignedUrlResult
{
    public required string Url { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}

public sealed record StoredFileInfo
{
    public required string Path { get; init; }
    public required long SizeBytes { get; init; }
    public required DateTimeOffset LastModifiedUtc { get; init; }
    public required string ContentType { get; init; }
}

public interface IStorageProvider
{
    StorageProviderType ProviderType { get; }

    Task<UploadResult> UploadAsync(
        Stream content,
        string storageKey,
        string contentType,
        string originalFileName,
        CancellationToken cancellationToken = default);

    Task<DownloadInfo?> DownloadAsync(string storageKey, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken = default);

    Task<SignedUrlResult> GenerateSignedDownloadUrlAsync(
        string storageKey,
        TimeSpan expiry,
        CancellationToken cancellationToken = default);

    Task<long> GetFileSizeAsync(string storageKey, CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> GetLastModifiedAsync(string storageKey, CancellationToken cancellationToken = default);

    Task<IEnumerable<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default);

    IAsyncEnumerable<StoredFileInfo> ListFilesAsync(string prefix, CancellationToken cancellationToken = default);

    Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default);

    Task<UploadResult> UploadMultipartAsync(
        string storageKey,
        string contentType,
        string originalFileName,
        IAsyncEnumerable<byte[]> chunks,
        CancellationToken cancellationToken = default);
}

public interface IStorageService
{
    Task<UploadResult> UploadResourceAsync(
        Stream content,
        string originalFileName,
        string contentType,
        Guid lessonId,
        CancellationToken cancellationToken = default);

    Task<UploadResult> UploadResourceMultipartAsync(
        string storageKey,
        string contentType,
        string originalFileName,
        IAsyncEnumerable<byte[]> chunks,
        CancellationToken cancellationToken = default);

    Task<DownloadInfo?> DownloadResourceAsync(string storageKey, CancellationToken cancellationToken = default);

    Task<bool> DeleteResourceAsync(string storageKey, CancellationToken cancellationToken = default);

    Task<SignedUrlResult> GetSignedDownloadUrlAsync(string storageKey, TimeSpan? expiry = null, CancellationToken cancellationToken = default);

    bool IsMimeTypeAllowed(string contentType);

    long GetMaxFileSize();

    string GenerateStorageKey(Guid lessonId, string originalFileName);
}