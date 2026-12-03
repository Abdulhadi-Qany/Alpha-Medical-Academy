using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Storage;

public sealed class S3StorageProvider : IStorageProvider
{
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;
    private readonly string? _cdnUrl;
    private readonly bool _enableSignedUrls;
    private readonly TimeSpan _signedUrlExpiry;

    public StorageProviderType ProviderType => StorageProviderType.S3;

    public S3StorageProvider(IOptions<StorageOptions> options)
    {
        var opts = options.Value.S3;
        var config = new AmazonS3Config
        {
            RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(opts.Region),
            ServiceURL = opts.EndpointUrl
        };
        _s3Client = new AmazonS3Client(opts.AccessKey, opts.SecretKey, config);
        _bucketName = opts.BucketName;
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
        var request = new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = storageKey,
            InputStream = content,
            ContentType = contentType,
            Metadata =
            {
                ["original-filename"] = originalFileName
            }
        };

        await _s3Client.PutObjectAsync(request, cancellationToken);

        var headResponse = await _s3Client.GetObjectMetadataAsync(_bucketName, storageKey, cancellationToken);
        var publicUrl = _cdnUrl != null ? $"{_cdnUrl}/{storageKey}" : $"https://{_bucketName}.s3.amazonaws.com/{storageKey}";

        string? signedUrl = null;
        DateTimeOffset? signedUrlExpiresAt = null;

        if (_enableSignedUrls)
        {
            var urlRequest = new GetPreSignedUrlRequest
            {
                BucketName = _bucketName,
                Key = storageKey,
                Verb = HttpVerb.GET,
                Expires = DateTime.UtcNow.Add(_signedUrlExpiry)
            };
            signedUrl = _s3Client.GetPreSignedURL(urlRequest);
            signedUrlExpiresAt = DateTimeOffset.UtcNow.Add(_signedUrlExpiry);
        }

        return new UploadResult
        {
            StorageKey = storageKey,
            PublicUrl = publicUrl,
            FileSizeBytes = headResponse.Headers.ContentLength,
            ContentType = contentType,
            SignedDownloadUrl = signedUrl,
            SignedUrlExpiresAt = signedUrlExpiresAt
        };
    }

    public async Task<DownloadInfo?> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _s3Client.GetObjectAsync(_bucketName, storageKey, cancellationToken);
            return new DownloadInfo
            {
                Content = response.ResponseStream,
                ContentType = response.Headers.ContentType,
                FileName = Path.GetFileName(storageKey),
                FileSizeBytes = response.ResponseStream.Length,
                LastModified = response.LastModified,
                ETag = response.ETag
            };
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<bool> DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await _s3Client.DeleteObjectAsync(_bucketName, storageKey, cancellationToken);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await _s3Client.GetObjectMetadataAsync(_bucketName, storageKey, cancellationToken);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task<SignedUrlResult> GenerateSignedDownloadUrlAsync(
        string storageKey,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        if (!await ExistsAsync(storageKey, cancellationToken))
        {
            throw new FileNotFoundException($"Resource not found: {storageKey}");
        }

        var urlRequest = new GetPreSignedUrlRequest
        {
            BucketName = _bucketName,
            Key = storageKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.Add(expiry)
        };
        var url = _s3Client.GetPreSignedURL(urlRequest);

        return new SignedUrlResult { Url = url, ExpiresAt = DateTimeOffset.UtcNow.Add(expiry) };
    }

    public async Task<long> GetFileSizeAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var metadata = await _s3Client.GetObjectMetadataAsync(_bucketName, storageKey, cancellationToken);
        return metadata.Headers.ContentLength;
    }

    public async Task<DateTimeOffset?> GetLastModifiedAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var metadata = await _s3Client.GetObjectMetadataAsync(_bucketName, storageKey, cancellationToken);
            return metadata.LastModified;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IEnumerable<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var request = new ListObjectsV2Request
        {
            BucketName = _bucketName,
            Prefix = prefix
        };

        var response = await _s3Client.ListObjectsV2Async(request, cancellationToken);
        return response.S3Objects.Select(o => o.Key);
    }

    public async IAsyncEnumerable<StoredFileInfo> ListFilesAsync(string prefix, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new ListObjectsV2Request
        {
            BucketName = _bucketName,
            Prefix = prefix
        };

        do
        {
            var response = await _s3Client.ListObjectsV2Async(request, cancellationToken);
            foreach (var o in response.S3Objects)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return new StoredFileInfo
                {
                    Path = o.Key,
                    SizeBytes = o.Size ?? 0,
                    LastModifiedUtc = o.LastModified ?? DateTimeOffset.MinValue,
                    ContentType = o.StorageClass // S3 doesn't store content type in list, use default
                };
            }
            request.ContinuationToken = response.NextContinuationToken;
        } while (request.ContinuationToken != null);
    }

    public async Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
    {
        var request = new CopyObjectRequest
        {
            SourceBucket = _bucketName,
            SourceKey = sourceKey,
            DestinationBucket = _bucketName,
            DestinationKey = destinationKey
        };
        await _s3Client.CopyObjectAsync(request, cancellationToken);
    }

    public async Task<UploadResult> UploadMultipartAsync(
        string storageKey,
        string contentType,
        string originalFileName,
        IAsyncEnumerable<byte[]> chunks,
        CancellationToken cancellationToken = default)
    {
        var initiateRequest = new InitiateMultipartUploadRequest
        {
            BucketName = _bucketName,
            Key = storageKey,
            ContentType = contentType,
            Metadata =
            {
                ["original-filename"] = originalFileName
            }
        };

        var initiateResponse = await _s3Client.InitiateMultipartUploadAsync(initiateRequest, cancellationToken);
        var uploadId = initiateResponse.UploadId;
        var partETags = new List<PartETag>();
        int partNumber = 1;

        try
        {
            await foreach (var chunk in chunks.WithCancellation(cancellationToken))
            {
                using var chunkStream = new MemoryStream(chunk);
                var uploadPartRequest = new UploadPartRequest
                {
                    BucketName = _bucketName,
                    Key = storageKey,
                    UploadId = uploadId,
                    PartNumber = partNumber,
                    InputStream = chunkStream,
                    PartSize = chunk.Length
                };

                var uploadPartResponse = await _s3Client.UploadPartAsync(uploadPartRequest, cancellationToken);
                partETags.Add(new PartETag { PartNumber = partNumber, ETag = uploadPartResponse.ETag });
                partNumber++;
            }

            var completeRequest = new CompleteMultipartUploadRequest
            {
                BucketName = _bucketName,
                Key = storageKey,
                UploadId = uploadId,
                PartETags = partETags
            };

            await _s3Client.CompleteMultipartUploadAsync(completeRequest, cancellationToken);
        }
        catch
        {
            await _s3Client.AbortMultipartUploadAsync(new AbortMultipartUploadRequest
            {
                BucketName = _bucketName,
                Key = storageKey,
                UploadId = uploadId
            }, cancellationToken);
            throw;
        }

        var metadata = await _s3Client.GetObjectMetadataAsync(_bucketName, storageKey, cancellationToken);
        var publicUrl = _cdnUrl != null ? $"{_cdnUrl}/{storageKey}" : $"https://{_bucketName}.s3.amazonaws.com/{storageKey}";

        return new UploadResult
        {
            StorageKey = storageKey,
            PublicUrl = publicUrl,
            FileSizeBytes = metadata.Headers.ContentLength,
            ContentType = contentType
        };
    }
}