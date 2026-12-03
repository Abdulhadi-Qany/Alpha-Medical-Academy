using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Storage;

public sealed class StorageService : IStorageService
{
    private readonly IStorageProvider _provider;
    private readonly StorageOptions _options;

    public StorageService(IStorageProvider provider, IOptions<StorageOptions> options)
    {
        _provider = provider;
        _options = options.Value;
    }

    public async Task<UploadResult> UploadResourceAsync(
        Stream content,
        string originalFileName,
        string contentType,
        Guid lessonId,
        CancellationToken cancellationToken = default)
    {
        if (!_options.AllowedMimeTypes.Contains(contentType))
        {
            throw new InvalidOperationException($"File type '{contentType}' is not allowed");
        }

        var storageKey = GenerateStorageKey(lessonId, originalFileName);
        return await _provider.UploadAsync(content, storageKey, contentType, originalFileName, cancellationToken);
    }

    public async Task<UploadResult> UploadResourceMultipartAsync(
        string storageKey,
        string contentType,
        string originalFileName,
        IAsyncEnumerable<byte[]> chunks,
        CancellationToken cancellationToken = default)
    {
        if (!_options.AllowedMimeTypes.Contains(contentType))
        {
            throw new InvalidOperationException($"File type '{contentType}' is not allowed");
        }

        return await _provider.UploadMultipartAsync(storageKey, contentType, originalFileName, chunks, cancellationToken);
    }

    public async Task<DownloadInfo?> DownloadResourceAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        return await _provider.DownloadAsync(storageKey, cancellationToken);
    }

    public async Task<bool> DeleteResourceAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        return await _provider.DeleteAsync(storageKey, cancellationToken);
    }

    public async Task<SignedUrlResult> GetSignedDownloadUrlAsync(string storageKey, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        var effectiveExpiry = expiry ?? _options.SignedUrlExpiry;
        return await _provider.GenerateSignedDownloadUrlAsync(storageKey, effectiveExpiry, cancellationToken);
    }

    public bool IsMimeTypeAllowed(string contentType) => _options.AllowedMimeTypes.Contains(contentType);

    public long GetMaxFileSize() => _options.MaxFileSizeBytes;

    public string GenerateStorageKey(Guid lessonId, string originalFileName)
    {
        var extension = Path.GetExtension(originalFileName);
        var sanitizedFileName = Path.GetFileNameWithoutExtension(originalFileName)
            .Replace(" ", "-")
            .Replace("&", "and");
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss");
        var guid = Guid.NewGuid().ToString("N")[..8];
        return $"lessons/{lessonId}/{timestamp}_{guid}_{sanitizedFileName}{extension}";
    }
}