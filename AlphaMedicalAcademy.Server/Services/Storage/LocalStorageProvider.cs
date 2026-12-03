using System.IO;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Storage;

public sealed class LocalStorageProvider : IStorageProvider
{
    private readonly string _rootPath;
    private readonly string _publicUrlPrefix;
    private readonly bool _enableSignedUrls;
    private readonly TimeSpan _signedUrlExpiry;

    public StorageProviderType ProviderType => StorageProviderType.Local;

    public LocalStorageProvider(IOptions<StorageOptions> options)
    {
        var opts = options.Value;
        _rootPath = string.IsNullOrWhiteSpace(opts.LocalRootPath)
            ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "resources")
            : opts.LocalRootPath;
        _publicUrlPrefix = opts.LocalPublicUrlPrefix.TrimEnd('/');
        _enableSignedUrls = opts.EnableSignedUrls;
        _signedUrlExpiry = opts.SignedUrlExpiry;

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<UploadResult> UploadAsync(
        Stream content,
        string storageKey,
        string contentType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fileStream, cancellationToken);
        await fileStream.FlushAsync(cancellationToken);

        var fileInfo = new System.IO.FileInfo(fullPath);
        var publicUrl = $"{_publicUrlPrefix}/{storageKey}";
        string? signedUrl = null;
        DateTimeOffset? signedUrlExpiresAt = null;

        if (_enableSignedUrls)
        {
            var expiry = _signedUrlExpiry;
            signedUrl = $"/api/v1/resources/signed-download?key={Uri.EscapeDataString(storageKey)}&expiry={expiry.TotalSeconds}";
            signedUrlExpiresAt = DateTimeOffset.UtcNow.Add(expiry);
        }

        return new UploadResult
        {
            StorageKey = storageKey,
            PublicUrl = publicUrl,
            FileSizeBytes = fileInfo.Length,
            ContentType = contentType,
            SignedDownloadUrl = signedUrl,
            SignedUrlExpiresAt = signedUrlExpiresAt
        };
    }

    public async Task<DownloadInfo?> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        var fileInfo = new System.IO.FileInfo(fullPath);
        var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);

        return new DownloadInfo
        {
            Content = stream,
            ContentType = GetContentTypeFromExtension(Path.GetExtension(fullPath)),
            FileName = Path.GetFileName(storageKey),
            FileSizeBytes = fileInfo.Length,
            LastModified = fileInfo.LastWriteTimeUtc,
            ETag = $"\"{fileInfo.LastWriteTimeUtc.Ticks:x}\""
        };
    }

    public Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        return Task.FromResult(File.Exists(fullPath));
    }

    public Task<SignedUrlResult> GenerateSignedDownloadUrlAsync(
        string storageKey,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Resource not found: {storageKey}");
        }

        var url = $"/api/v1/resources/signed-download?key={Uri.EscapeDataString(storageKey)}&expiry={expiry.TotalSeconds}";
        var expiresAt = DateTimeOffset.UtcNow.Add(expiry);

        return Task.FromResult(new SignedUrlResult { Url = url, ExpiresAt = expiresAt });
    }

    public Task<long> GetFileSizeAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        if (File.Exists(fullPath))
        {
            return Task.FromResult(new System.IO.FileInfo(fullPath).Length);
        }
        return Task.FromResult(0L);
    }

    public Task<DateTimeOffset?> GetLastModifiedAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        if (File.Exists(fullPath))
        {
            return Task.FromResult<DateTimeOffset?>(File.GetLastWriteTimeUtc(fullPath));
        }
        return Task.FromResult<DateTimeOffset?>(null);
    }

    public async Task<IEnumerable<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var searchPath = Path.Combine(_rootPath, prefix);
        var directory = Path.GetDirectoryName(searchPath) ?? _rootPath;
        var pattern = Path.GetFileName(searchPath);
        if (string.IsNullOrEmpty(pattern) || pattern == "*")
        {
            pattern = "*";
        }

        if (!Directory.Exists(directory))
        {
            return [];
        }

        var files = Directory.GetFiles(directory, pattern, SearchOption.AllDirectories);
        var relativeKeys = files
            .Select(f => Path.GetRelativePath(_rootPath, f).Replace('\\', '/'))
            .ToList();

        return relativeKeys;
    }

    public async IAsyncEnumerable<StoredFileInfo> ListFilesAsync(string prefix, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var searchPath = Path.Combine(_rootPath, prefix);
        var directory = Path.GetDirectoryName(searchPath) ?? _rootPath;
        var pattern = Path.GetFileName(searchPath);
        if (string.IsNullOrEmpty(pattern) || pattern == "*")
        {
            pattern = "*";
        }

        if (!Directory.Exists(directory))
        {
            yield break;
        }

        var files = Directory.GetFiles(directory, pattern, SearchOption.AllDirectories);
        foreach (var f in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fileInfo = new System.IO.FileInfo(f);
            var relativePath = Path.GetRelativePath(_rootPath, f).Replace('\\', '/');
            yield return new StoredFileInfo
            {
                Path = relativePath,
                SizeBytes = fileInfo.Length,
                LastModifiedUtc = fileInfo.LastWriteTimeUtc,
                ContentType = GetContentTypeFromExtension(Path.GetExtension(f))
            };
        }
    }

    public Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
    {
        var sourcePath = GetFullPath(sourceKey);
        var destPath = GetFullPath(destinationKey);

        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException($"Source file not found: {sourceKey}");
        }

        var destDirectory = Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(destDirectory))
        {
            Directory.CreateDirectory(destDirectory);
        }

        File.Copy(sourcePath, destPath, overwrite: true);
        return Task.CompletedTask;
    }

    public async Task<UploadResult> UploadMultipartAsync(
        string storageKey,
        string contentType,
        string originalFileName,
        IAsyncEnumerable<byte[]> chunks,
        CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(storageKey);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await foreach (var chunk in chunks.WithCancellation(cancellationToken))
        {
            await fileStream.WriteAsync(chunk, cancellationToken);
        }
        await fileStream.FlushAsync(cancellationToken);

        var fileInfo = new System.IO.FileInfo(fullPath);
        var publicUrl = $"{_publicUrlPrefix}/{storageKey}";

        return new UploadResult
        {
            StorageKey = storageKey,
            PublicUrl = publicUrl,
            FileSizeBytes = fileInfo.Length,
            ContentType = contentType
        };
    }

    private string GetFullPath(string storageKey)
    {
        var sanitizedKey = storageKey.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        return Path.Combine(_rootPath, sanitizedKey);
    }

    private static string GetContentTypeFromExtension(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".mp3" => "audio/mpeg",
            ".wav" => "audio/wav",
            ".ogg" => "audio/ogg",
            ".mp4" => "video/mp4",
            ".webm" => "video/webm",
            ".csv" => "text/csv",
            ".zip" => "application/zip",
            ".7z" => "application/x-7z-compressed",
            _ => "application/octet-stream"
        };
    }
}