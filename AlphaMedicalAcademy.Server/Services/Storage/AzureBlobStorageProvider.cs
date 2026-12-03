using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Storage;

public sealed class AzureBlobStorageProvider : IStorageProvider
{
    private readonly BlobContainerClient _containerClient;
    private readonly string? _cdnUrl;
    private readonly bool _enableSignedUrls;
    private readonly TimeSpan _signedUrlExpiry;

    public StorageProviderType ProviderType => StorageProviderType.AzureBlob;

    public AzureBlobStorageProvider(IOptions<StorageOptions> options)
    {
        var opts = options.Value.AzureBlob;
        var blobServiceClient = new BlobServiceClient(opts.ConnectionString);
        _containerClient = blobServiceClient.GetBlobContainerClient(opts.ContainerName);
        _containerClient.CreateIfNotExists(PublicAccessType.None);
        _cdnUrl = opts.CdnUrl?.TrimEnd('/');
        _enableSignedUrls = opts.EnableSignedUrls;
        _signedUrlExpiry = opts.SignedUrlExpiry;
    }

    public async Task<UploadResult> UploadAsync(
        Stream content,
        string storageKey,
        string contentType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        var httpHeaders = new BlobHttpHeaders { ContentType = contentType };
        await blobClient.UploadAsync(content, httpHeaders, cancellationToken: cancellationToken);

        var properties = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);
        var publicUrl = _cdnUrl != null ? $"{_cdnUrl}/{storageKey}" : blobClient.Uri.ToString();

        string? signedUrl = null;
        DateTimeOffset? signedUrlExpiresAt = null;

        if (_enableSignedUrls)
        {
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _containerClient.Name,
                BlobName = storageKey,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.Add(_signedUrlExpiry)
            };
            sasBuilder.SetPermissions(BlobSasPermissions.Read);
            signedUrl = blobClient.GenerateSasUri(sasBuilder).ToString();
            signedUrlExpiresAt = DateTimeOffset.UtcNow.Add(_signedUrlExpiry);
        }

        return new UploadResult
        {
            StorageKey = storageKey,
            PublicUrl = publicUrl,
            FileSizeBytes = properties.Value.ContentLength,
            ContentType = contentType,
            SignedDownloadUrl = signedUrl,
            SignedUrlExpiresAt = signedUrlExpiresAt
        };
    }

    public async Task<DownloadInfo?> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        var response = await blobClient.DownloadStreamingAsync(cancellationToken: cancellationToken);

        if (response.Value == null)
        {
            return null;
        }

        return new DownloadInfo
        {
            Content = response.Value.Content,
            ContentType = response.Value.Details.ContentType,
            FileName = Path.GetFileName(storageKey),
            FileSizeBytes = response.Value.Details.ContentLength,
            LastModified = response.Value.Details.LastModified,
            ETag = response.Value.Details.ETag.ToString()
        };
    }

    public async Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        var response = await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
        return response.Value;
    }

    public async Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        var response = await blobClient.ExistsAsync(cancellationToken);
        return response.Value;
    }

    public async Task<SignedUrlResult> GenerateSignedDownloadUrlAsync(
        string storageKey,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        if (!await blobClient.ExistsAsync(cancellationToken))
        {
            throw new FileNotFoundException($"Resource not found: {storageKey}");
        }

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = _containerClient.Name,
            BlobName = storageKey,
            Resource = "b",
            ExpiresOn = DateTimeOffset.UtcNow.Add(expiry)
        };
        sasBuilder.SetPermissions(BlobSasPermissions.Read);
        var url = blobClient.GenerateSasUri(sasBuilder).ToString();

        return new SignedUrlResult { Url = url, ExpiresAt = DateTimeOffset.UtcNow.Add(expiry) };
    }

    public async Task<long> GetFileSizeAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        var properties = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);
        return properties.Value.ContentLength;
    }

    public async Task<DateTimeOffset?> GetLastModifiedAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(storageKey);
        var properties = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);
        return properties.Value.LastModified;
    }

    public async Task<IEnumerable<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var keys = new List<string>();
        await foreach (var blob in _containerClient.GetBlobsAsync(prefix: prefix, cancellationToken: cancellationToken))
        {
            keys.Add(blob.Name);
        }
        return keys;
    }

    public async IAsyncEnumerable<StoredFileInfo> ListFilesAsync(string prefix, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var blob in _containerClient.GetBlobsAsync(prefix: prefix, cancellationToken: cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new StoredFileInfo
            {
                Path = blob.Name,
                SizeBytes = blob.Properties.ContentLength ?? 0,
                LastModifiedUtc = blob.Properties.LastModified ?? DateTimeOffset.MinValue,
                ContentType = blob.Properties.ContentType ?? "application/octet-stream"
            };
        }
    }

    public async Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
    {
        var sourceBlob = _containerClient.GetBlobClient(sourceKey);
        var destBlob = _containerClient.GetBlobClient(destinationKey);
        await destBlob.StartCopyFromUriAsync(sourceBlob.Uri, cancellationToken: cancellationToken);
    }

    public async Task<UploadResult> UploadMultipartAsync(
        string storageKey,
        string contentType,
        string originalFileName,
        IAsyncEnumerable<byte[]> chunks,
        CancellationToken cancellationToken = default)
    {
        var blockBlobClient = _containerClient.GetBlockBlobClient(storageKey);
        var httpHeaders = new BlobHttpHeaders { ContentType = contentType };

        var blockIds = new List<string>();
        int blockNumber = 0;

        await foreach (var chunk in chunks.WithCancellation(cancellationToken))
        {
            var blockId = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{blockNumber:D6}"));
            blockIds.Add(blockId);
            await blockBlobClient.StageBlockAsync(blockId, new MemoryStream(chunk), cancellationToken: cancellationToken);
            blockNumber++;
        }

        await blockBlobClient.CommitBlockListAsync(blockIds, httpHeaders, cancellationToken: cancellationToken);

        var properties = await blockBlobClient.GetPropertiesAsync(cancellationToken: cancellationToken);
        var publicUrl = _cdnUrl != null ? $"{_cdnUrl}/{storageKey}" : blockBlobClient.Uri.ToString();

        return new UploadResult
        {
            StorageKey = storageKey,
            PublicUrl = publicUrl,
            FileSizeBytes = properties.Value.ContentLength,
            ContentType = contentType
        };
    }
}