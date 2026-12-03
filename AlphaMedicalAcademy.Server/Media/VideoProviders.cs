using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Media;

public sealed class LocalVideoProvider : IVideoProvider
{
    public VideoProviderType ProviderType => VideoProviderType.Mux; // Used as fallback type, but clearly labeled as local dev

    public Task<CreateVideoUploadResult> CreateUploadAsync(string title, string? description, CancellationToken cancellationToken)
    {
        var assetId = Guid.NewGuid().ToString("N")[..16];
        var uploadId = Guid.NewGuid().ToString("N")[..16];
        var uploadUrl = $"/api/v1/local/video/upload/{uploadId}";

        return Task.FromResult(new CreateVideoUploadResult(
            assetId,
            uploadId,
            uploadUrl,
            assetId,
            new Dictionary<string, string>
            {
                ["X-Local-Dev"] = "true",
                ["X-Provider"] = "LocalDevelopment"
            }));
    }

    public Task<VideoAssetStatusResult> GetAssetStatusAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        return Task.FromResult(new VideoAssetStatusResult(
            VideoProcessingStatus.Ready,
            providerAssetId,
            $"/api/v1/local/video/playback/{providerAssetId}.m3u8",
            $"/api/v1/local/video/thumbnail/{providerAssetId}.jpg",
            3600,
            "Local development adapter — not a real video provider. Configure Mux, Cloudflare Stream, or Bunny Stream for production use."));
    }

    public Task<PlaybackInformationResult> GetPlaybackInformationAsync(string providerAssetId, string? playbackId, Guid studentId, CancellationToken cancellationToken)
    {
        return Task.FromResult(new PlaybackInformationResult(
            $"/api/v1/local/video/playback/{providerAssetId}.m3u8",
            "local-dev-token-not-for-production",
            []));
    }

    public Task<string?> GenerateSecurePlaybackTokenAsync(string providerAssetId, string? playbackId, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>($"local-dev-token-{Guid.NewGuid().ToString("N")[..16]}");
    }

    public Task DeleteAssetAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task<bool> ValidateWebhookAsync(HttpRequest request, string rawBody, CancellationToken cancellationToken)
    {
        return Task.FromResult(false);
    }
}

public sealed class MuxVideoProvider(IHttpClientFactory httpClientFactory, IOptions<VideoProviderOptions> options) : IVideoProvider
{
    public VideoProviderType ProviderType => VideoProviderType.Mux;

    public async Task<CreateVideoUploadResult> CreateUploadAsync(string title, string? description, CancellationToken cancellationToken)
    {
        var settings = options.Value.Mux;
        if (string.IsNullOrWhiteSpace(settings.TokenId) || string.IsNullOrWhiteSpace(settings.TokenSecret))
            throw new InvalidOperationException("Configure VideoProviders:Mux:TokenId and TokenSecret.");
        var client = httpClientFactory.CreateClient("Mux");
        var credential = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.TokenId}:{settings.TokenSecret}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credential);
        using var response = await client.PostAsJsonAsync("/video/v1/uploads", new
        {
            cors_origin = "*",
            new_asset_settings = new { playback_policy = new[] { "signed" }, passthrough = title }
        }, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Mux upload creation failed: {json}");
        using var document = JsonDocument.Parse(json);
        var data = document.RootElement.GetProperty("data");
        var uploadId = data.GetProperty("id").GetString()!;
        var uploadUrl = data.GetProperty("url").GetString()!;
        var assetId = data.TryGetProperty("asset_id", out var assetIdElement) ? assetIdElement.GetString() : null;
        return new CreateVideoUploadResult(assetId ?? uploadId, uploadId, uploadUrl, null, null);
    }

    public async Task<VideoAssetStatusResult> GetAssetStatusAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        var settings = options.Value.Mux;
        var client = httpClientFactory.CreateClient("Mux");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.TokenId}:{settings.TokenSecret}")));
        using var assetResponse = await client.GetAsync($"/video/v1/assets/{providerAssetId}", cancellationToken);
        var resolvedAssetId = providerAssetId;
        string json;
        if (!assetResponse.IsSuccessStatusCode)
        {
            using var uploadResponse = await client.GetAsync($"/video/v1/uploads/{providerAssetId}", cancellationToken);
            json = await uploadResponse.Content.ReadAsStringAsync(cancellationToken);
            if (!uploadResponse.IsSuccessStatusCode) throw new InvalidOperationException($"Mux asset status failed: {json}");
            using var uploadDocument = JsonDocument.Parse(json);
            var uploadData = uploadDocument.RootElement.GetProperty("data");
            resolvedAssetId = uploadData.TryGetProperty("asset_id", out var resolvedAssetElement)
                ? resolvedAssetElement.GetString() ?? providerAssetId : providerAssetId;
            if (resolvedAssetId == providerAssetId)
                return new VideoAssetStatusResult(VideoProcessingStatus.Processing, null, null, null, null, null);
            using var resolvedAssetResponse = await client.GetAsync($"/video/v1/assets/{resolvedAssetId}", cancellationToken);
            json = await resolvedAssetResponse.Content.ReadAsStringAsync(cancellationToken);
            if (!resolvedAssetResponse.IsSuccessStatusCode) throw new InvalidOperationException($"Mux asset status failed: {json}");
        }
        else
        {
            json = await assetResponse.Content.ReadAsStringAsync(cancellationToken);
        }
        using var document = JsonDocument.Parse(json);
        var data = document.RootElement.GetProperty("data");
        var status = data.GetProperty("status").GetString();
        var playbackId = data.TryGetProperty("playback_ids", out var playbackIds) && playbackIds.GetArrayLength() > 0
            ? playbackIds[0].TryGetProperty("id", out var id) ? id.GetString() : null : null;
        var duration = data.TryGetProperty("duration", out var durationElement) ? (int?)Math.Max(0, (int)Math.Round(durationElement.GetDouble())) : null;
        var error = data.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object
            ? errors.TryGetProperty("messages", out var messages) ? string.Join("; ", messages.EnumerateArray().Select(item => item.GetString())) : null : null;
        var mappedStatus = status switch { "ready" => VideoProcessingStatus.Ready, "errored" => VideoProcessingStatus.Failed, "preparing" => VideoProcessingStatus.Processing, _ => VideoProcessingStatus.Uploading };
        var playbackUrl = playbackId is null ? null : $"https://stream.mux.com/{playbackId}.m3u8";
        var thumbnail = playbackId is null ? null : $"https://image.mux.com/{playbackId}/thumbnail.jpg";
        return new VideoAssetStatusResult(mappedStatus, playbackId, playbackUrl, thumbnail, duration, error);
    }

    public Task<PlaybackInformationResult> GetPlaybackInformationAsync(string providerAssetId, string? playbackId, Guid studentId, CancellationToken cancellationToken) =>
        Task.FromResult(new PlaybackInformationResult(playbackId is null ? null : $"https://stream.mux.com/{playbackId}.m3u8", null, []));

    public Task<string?> GenerateSecurePlaybackTokenAsync(string providerAssetId, string? playbackId, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var settings = options.Value.Mux;
        if (string.IsNullOrWhiteSpace(settings.SigningKeyId) || string.IsNullOrWhiteSpace(settings.SigningPrivateKey))
            return Task.FromResult<string?>(null);

        try
        {
            var expiration = DateTimeOffset.UtcNow.Add(lifetime).ToUnixTimeSeconds();
            var header = Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"alg\":\"RS256\",\"typ\":\"JWT\"}")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{{\"sub\":\"{playbackId}\",\"exp\":{expiration},\"kid\":\"{settings.SigningKeyId}\"}}")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            
            using var rsa = RSA.Create();
            rsa.ImportFromPem(settings.SigningPrivateKey);
            var signatureBytes = rsa.SignData(Encoding.UTF8.GetBytes($"{header}.{payload}"), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var signature = Convert.ToBase64String(signatureBytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            
            return Task.FromResult<string?>($"{header}.{payload}.{signature}");
        }
        catch
        {
            return Task.FromResult<string?>(null);
        }
    }

    public async Task DeleteAssetAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        var settings = options.Value.Mux;
        var client = httpClientFactory.CreateClient("Mux");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.TokenId}:{settings.TokenSecret}")));
        using var response = await client.DeleteAsync($"/video/v1/assets/{providerAssetId}", cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Mux asset deletion failed.");
    }

    public Task<bool> ValidateWebhookAsync(HttpRequest request, string rawBody, CancellationToken cancellationToken)
    {
        var secret = options.Value.Mux.WebhookSigningSecret;
        if (string.IsNullOrWhiteSpace(secret)) return Task.FromResult(false);
        var signature = request.Headers["mux-signature"].ToString();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();
        return Task.FromResult(!string.IsNullOrWhiteSpace(signature) && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant())));
    }
}

public sealed class CloudflareStreamVideoProvider(IHttpClientFactory httpClientFactory, IOptions<VideoProviderOptions> options) : IVideoProvider
{
    public VideoProviderType ProviderType => VideoProviderType.CloudflareStream;

    public async Task<CreateVideoUploadResult> CreateUploadAsync(string title, string? description, CancellationToken cancellationToken)
    {
        var settings = options.Value.CloudflareStream;
        if (string.IsNullOrWhiteSpace(settings.AccountId) || string.IsNullOrWhiteSpace(settings.ApiToken))
            throw new InvalidOperationException("Configure VideoProviders:CloudflareStream:AccountId and ApiToken.");
        var client = httpClientFactory.CreateClient("CloudflareStream");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiToken);
        using var response = await client.PostAsJsonAsync($"/client/v4/accounts/{settings.AccountId}/stream/direct_upload", new
        { maxDurationSeconds = 14400, requireSignedURLs = true, meta = new { name = title, description } }, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Cloudflare upload creation failed: {json}");
        using var document = JsonDocument.Parse(json);
        var result = document.RootElement.GetProperty("result");
        var uploadUrl = result.GetProperty("uploadURL").GetString()!;
        var uid = result.GetProperty("uid").GetString()!;
        return new CreateVideoUploadResult(uid, uid, uploadUrl, uid, null);
    }

    public async Task<VideoAssetStatusResult> GetAssetStatusAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        var settings = options.Value.CloudflareStream;
        var client = httpClientFactory.CreateClient("CloudflareStream");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiToken);
        using var response = await client.GetAsync($"/client/v4/accounts/{settings.AccountId}/stream/{providerAssetId}", cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Cloudflare asset status failed: {json}");
        using var document = JsonDocument.Parse(json);
        var result = document.RootElement.GetProperty("result");
        var ready = result.TryGetProperty("readyToStream", out var readyElement) && readyElement.GetBoolean();
        var status = ready ? VideoProcessingStatus.Ready : VideoProcessingStatus.Processing;
        var duration = result.TryGetProperty("duration", out var durationElement) ? (int?)Math.Round(durationElement.GetDouble()) : null;
        var thumbnail = $"https://customer-{settings.AccountId}.cloudflarestream.com/{providerAssetId}/thumbnails/thumbnail.jpg";
        var playbackUrl = !string.IsNullOrWhiteSpace(settings.CustomerSubdomain)
            ? $"https://{settings.CustomerSubdomain}/{providerAssetId}/manifest/video.m3u8"
            : $"https://customer-{settings.AccountId}.cloudflarestream.com/{providerAssetId}/manifest/video.m3u8";
        return new VideoAssetStatusResult(status, providerAssetId, playbackUrl, thumbnail, duration, null);
    }

    public Task<PlaybackInformationResult> GetPlaybackInformationAsync(string providerAssetId, string? playbackId, Guid studentId, CancellationToken cancellationToken)
    {
        var settings = options.Value.CloudflareStream;
        var playbackUrl = !string.IsNullOrWhiteSpace(settings.CustomerSubdomain)
            ? $"https://{settings.CustomerSubdomain}/{providerAssetId}/manifest/video.m3u8"
            : $"https://customer-{settings.AccountId}.cloudflarestream.com/{providerAssetId}/manifest/video.m3u8";
        return Task.FromResult(new PlaybackInformationResult(playbackUrl, null, []));
    }

    public Task<string?> GenerateSecurePlaybackTokenAsync(string providerAssetId, string? playbackId, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var secret = options.Value.CloudflareStream.WebhookSigningSecret;
        if (string.IsNullOrWhiteSpace(secret)) return Task.FromResult<string?>(null);
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var payload = $"{providerAssetId}:{DateTimeOffset.UtcNow.Add(lifetime).ToUnixTimeSeconds()}";
        return Task.FromResult<string?>($"{Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("+", "-").Replace("/", "_").TrimEnd('=')}.{Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)).TrimEnd('=')}");
    }

    public async Task DeleteAssetAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        var settings = options.Value.CloudflareStream;
        var client = httpClientFactory.CreateClient("CloudflareStream");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiToken);
        using var response = await client.DeleteAsync($"/client/v4/accounts/{settings.AccountId}/stream/{providerAssetId}", cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Cloudflare asset deletion failed.");
    }

    public Task<bool> ValidateWebhookAsync(HttpRequest request, string rawBody, CancellationToken cancellationToken)
    {
        var secret = options.Value.CloudflareStream.WebhookSigningSecret;
        if (string.IsNullOrWhiteSpace(secret)) return Task.FromResult(false);
        var signature = request.Headers["webhook-signature"].ToString();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();
        return Task.FromResult(!string.IsNullOrWhiteSpace(signature) && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant())));
    }
}

public sealed class BunnyStreamVideoProvider(IHttpClientFactory httpClientFactory, IOptions<VideoProviderOptions> options) : IVideoProvider
{
    public VideoProviderType ProviderType => VideoProviderType.BunnyStream;

    public async Task<CreateVideoUploadResult> CreateUploadAsync(string title, string? description, CancellationToken cancellationToken)
    {
        var settings = options.Value.BunnyStream;
        if (string.IsNullOrWhiteSpace(settings.LibraryId) || string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new InvalidOperationException("Configure VideoProviders:BunnyStream:LibraryId and ApiKey.");
        var client = httpClientFactory.CreateClient("BunnyStream");
        client.DefaultRequestHeaders.Add("AccessKey", settings.ApiKey);
        using var response = await client.PostAsJsonAsync($"/library/{settings.LibraryId}/videos", new { title, description }, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Bunny upload creation failed: {json}");
        using var document = JsonDocument.Parse(json);
        var guid = document.RootElement.GetProperty("guid").GetString()!;
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = settings.ApiKey,
            ["LibraryId"] = settings.LibraryId,
            ["VideoGuid"] = guid
        };
        return new CreateVideoUploadResult(guid, guid, "https://video.bunnycdn.com/tusupload", guid, headers);
    }

    public async Task<VideoAssetStatusResult> GetAssetStatusAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        var settings = options.Value.BunnyStream;
        var client = httpClientFactory.CreateClient("BunnyStream");
        client.DefaultRequestHeaders.Add("AccessKey", settings.ApiKey);
        using var response = await client.GetAsync($"/library/{settings.LibraryId}/videos/{providerAssetId}", cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Bunny asset status failed: {json}");
        using var document = JsonDocument.Parse(json);
        var result = document.RootElement;
        var statusCode = result.TryGetProperty("status", out var statusElement) ? statusElement.GetInt32() : 0;
        var status = statusCode switch { 4 => VideoProcessingStatus.Ready, 5 => VideoProcessingStatus.Failed, 3 => VideoProcessingStatus.Processing, _ => VideoProcessingStatus.Uploading };
        var duration = result.TryGetProperty("length", out var lengthElement) ? (int?)Math.Round(lengthElement.GetDouble()) : null;
        var error = status == VideoProcessingStatus.Failed ? "Bunny Stream processing failed." : null;
        var playbackUrl = $"https://iframe.mediadelivery.net/embed/{settings.LibraryId}/{providerAssetId}";
        var thumbnail = $"https://{settings.CdnHostname}/{providerAssetId}/thumbnail.jpg";
        return new VideoAssetStatusResult(status, providerAssetId, playbackUrl, thumbnail, duration, error);
    }

    public Task<PlaybackInformationResult> GetPlaybackInformationAsync(string providerAssetId, string? playbackId, Guid studentId, CancellationToken cancellationToken)
    {
        var settings = options.Value.BunnyStream;
        var playbackUrl = $"https://iframe.mediadelivery.net/embed/{settings.LibraryId}/{providerAssetId}";
        return Task.FromResult(new PlaybackInformationResult(playbackUrl, null, []));
    }

    public Task<string?> GenerateSecurePlaybackTokenAsync(string providerAssetId, string? playbackId, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var settings = options.Value.BunnyStream;
        if (string.IsNullOrWhiteSpace(settings.CdnHostname) || string.IsNullOrWhiteSpace(settings.ApiKey)) return Task.FromResult<string?>(null);
        var expires = DateTimeOffset.UtcNow.Add(lifetime).ToUnixTimeSeconds();
        using var sha256 = SHA256.Create();
        var tokenHash = Convert.ToHexString(sha256.ComputeHash(Encoding.UTF8.GetBytes(settings.ApiKey + providerAssetId + expires))).ToLowerInvariant();
        return Task.FromResult<string?>($"{tokenHash}?expires={expires}");
    }

    public async Task DeleteAssetAsync(string providerAssetId, CancellationToken cancellationToken)
    {
        var settings = options.Value.BunnyStream;
        var client = httpClientFactory.CreateClient("BunnyStream");
        client.DefaultRequestHeaders.Add("AccessKey", settings.ApiKey);
        using var response = await client.DeleteAsync($"/library/{settings.LibraryId}/videos/{providerAssetId}", cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Bunny asset deletion failed.");
    }

    public Task<bool> ValidateWebhookAsync(HttpRequest request, string rawBody, CancellationToken cancellationToken)
    {
        var secret = options.Value.BunnyStream.WebhookSigningSecret;
        if (string.IsNullOrWhiteSpace(secret)) return Task.FromResult(false);
        var signature = request.Headers["Authorization"].ToString();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();
        return Task.FromResult(!string.IsNullOrWhiteSpace(signature) && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant())));
    }
}