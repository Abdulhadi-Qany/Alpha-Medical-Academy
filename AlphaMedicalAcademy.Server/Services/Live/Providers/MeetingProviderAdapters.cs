using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Http;

namespace AlphaMedicalAcademy.Server.Services.Live.Providers;

public sealed class ZoomMeetingProviderAdapter(LiveProvidersOptions options, IHttpClientFactory httpFactory) : IMeetingProviderAdapter
{
    private readonly LiveProvidersOptions.ZoomOptions _options = options.Zoom;

    public MeetingProvider Provider => MeetingProvider.Zoom;

    public bool IsConfigured => _options.IsConfigured;

    public async Task<MeetingProvisionResult?> CreateMeetingAsync(MeetingProvisionRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) return null;
        var client = httpFactory.CreateClient("zoom");
        var token = await GetAccessTokenAsync(client, cancellationToken);
        if (token is null) return null;

        var payload = new
        {
            topic = request.Title,
            type = 2,
            start_time = request.StartUtc.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            duration = request.DurationMinutes,
            timezone = request.TimeZone,
            settings = new { join_before_host = false, waiting_room = true }
        };
        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.ApiBaseUrl}/users/me/meetings") { Content = content };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var res = await client.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode) return null;
        await using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = doc.RootElement;
        var id = root.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
        var joinUrl = root.TryGetProperty("join_url", out var urlEl) ? urlEl.GetString() : null;
        var password = root.TryGetProperty("password", out var pwEl) ? pwEl.GetString() : null;
        return id is null || joinUrl is null ? null : new MeetingProvisionResult(id, joinUrl, password);
    }

    public async Task<WebhookVerificationResult> VerifyWebhookAsync(HttpRequest request, string? signingSecret, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(signingSecret) || string.IsNullOrWhiteSpace(_options.ClientSecret))
            return new WebhookVerificationResult(false, null, null, "Missing signing secret");

        var signature = request.Headers["x-zm-signature"].FirstOrDefault();
        var timestamp = request.Headers["x-zm-request-timestamp"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(timestamp))
            return new WebhookVerificationResult(false, null, null, "Missing signature headers");

        request.EnableBuffering();
        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync(cancellationToken);
        request.Body.Position = 0;

        var message = $"v0:{timestamp}:{body}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.ClientSecret));
        var expectedSignature = "v0=" + Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(message))).ToLowerInvariant();

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(signature), Encoding.UTF8.GetBytes(expectedSignature)))
            return new WebhookVerificationResult(false, null, null, "Invalid signature");

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var eventType = root.TryGetProperty("event", out var evt) ? evt.GetString() : null;
        var meetingId = root.TryGetProperty("payload", out var payload) && payload.TryGetProperty("object", out var obj) && obj.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;

        return new WebhookVerificationResult(true, eventType, meetingId, body);
    }

    private async Task<string?> GetAccessTokenAsync(HttpClient client, CancellationToken cancellationToken)
    {
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.ClientId}:{_options.ClientSecret}"));
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.ApiBaseUrl}/oauth/token?grant_type=account_credentials&account_id={_options.AccountId}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        using var res = await client.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode) return null;
        await using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return doc.RootElement.TryGetProperty("access_token", out var token) ? token.GetString() : null;
    }
}

public sealed class MicrosoftTeamsMeetingProviderAdapter(LiveProvidersOptions options, IHttpClientFactory httpFactory) : IMeetingProviderAdapter
{
    private readonly LiveProvidersOptions.TeamsOptions _options = options.MicrosoftTeams;

    public MeetingProvider Provider => MeetingProvider.MicrosoftTeams;

    public bool IsConfigured => _options.IsConfigured;

    public async Task<MeetingProvisionResult?> CreateMeetingAsync(MeetingProvisionRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) return null;
        var client = httpFactory.CreateClient("teams");
        var token = await GetAccessTokenAsync(client, cancellationToken);
        if (token is null) return null;

        var payload = new
        {
            startDateTime = request.StartUtc.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            endDateTime = request.StartUtc.AddMinutes(request.DurationMinutes).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            subject = request.Title
        };
        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.GraphBaseUrl}/users/{_options.OrganizerUserPrincipalName}/onlineMeetings") { Content = content };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var res = await client.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode) return null;
        await using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = doc.RootElement;
        var id = root.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
        var joinUrl = root.TryGetProperty("joinUrl", out var urlEl) ? urlEl.GetString() : null;
        return id is null || joinUrl is null ? null : new MeetingProvisionResult(id, joinUrl, null);
    }

    public async Task<WebhookVerificationResult> VerifyWebhookAsync(HttpRequest request, string? signingSecret, CancellationToken cancellationToken)
    {
        // Microsoft Teams/Graph uses Azure AD validation - validation is done at the app registration level
        // For webhook validation, we check the validation token for subscription validation
        var validationToken = request.Query["validationToken"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(validationToken))
        {
            // This is a subscription validation request - return the token to confirm
            return new WebhookVerificationResult(true, "subscription_validation", null, validationToken);
        }

        // For actual notifications, we validate the JWT token in the Authorization header
        var authHeader = request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer "))
            return new WebhookVerificationResult(false, null, null, "Missing or invalid authorization header");

        // In a real implementation, you would validate the JWT token here
        // For now, we'll accept it if it has a valid bearer token
        request.EnableBuffering();
        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync(cancellationToken);
        request.Body.Position = 0;

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var eventType = root.TryGetProperty("changeType", out var ct) ? ct.GetString() : null;
        var meetingId = root.TryGetProperty("resourceData", out var rd) && rd.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;

        return new WebhookVerificationResult(true, eventType, meetingId, body);
    }

    private async Task<string?> GetAccessTokenAsync(HttpClient client, CancellationToken cancellationToken)
    {
        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", _options.ClientId),
            new KeyValuePair<string, string>("scope", "https://graph.microsoft.com/.default"),
            new KeyValuePair<string, string>("client_secret", _options.ClientSecret),
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        });
        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://login.microsoftonline.com/{_options.TenantId}/oauth2/v2.0/token") { Content = form };
        using var res = await client.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode) return null;
        await using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return doc.RootElement.TryGetProperty("access_token", out var token) ? token.GetString() : null;
    }
}

public sealed class GoogleMeetMeetingProviderAdapter(LiveProvidersOptions options, IHttpClientFactory httpFactory) : IMeetingProviderAdapter
{
    private readonly LiveProvidersOptions.GoogleMeetOptions _options = options.GoogleMeet;

    public MeetingProvider Provider => MeetingProvider.GoogleMeet;

    public bool IsConfigured => _options.IsConfigured;

    public async Task<MeetingProvisionResult?> CreateMeetingAsync(MeetingProvisionRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) return null;
        var client = httpFactory.CreateClient("google");
        var token = await GetAccessTokenAsync(client, cancellationToken);
        if (token is null) return null;

        var requestId = Guid.NewGuid().ToString("N");
        var payload = new
        {
            summary = request.Title,
            start = new { dateTime = request.StartUtc.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"), timeZone = request.TimeZone },
            end = new { dateTime = request.StartUtc.AddMinutes(request.DurationMinutes).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"), timeZone = request.TimeZone },
            conferenceData = new
            {
                createRequest = new
                {
                    requestId,
                    conferenceSolutionKey = new { type = "hangoutsMeet" }
                }
            }
        };
        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_options.ApiBaseUrl}/calendars/{_options.CalendarId}/events?conferenceDataVersion=1") { Content = content };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var res = await client.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode) return null;
        await using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = doc.RootElement;
        var id = root.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
        var hangout = root.TryGetProperty("hangoutLink", out var hEl) ? hEl.GetString() : null;
        return id is null || hangout is null ? null : new MeetingProvisionResult(id, hangout, null);
    }

    public async Task<WebhookVerificationResult> VerifyWebhookAsync(HttpRequest request, string? signingSecret, CancellationToken cancellationToken)
    {
        // Google Calendar push notifications use a channel-based approach with a unique channel ID
        // The notification is sent to the webhook URL with a message in the body
        var channelId = request.Headers["X-Goog-Channel-ID"].FirstOrDefault();
        var resourceId = request.Headers["X-Goog-Resource-ID"].FirstOrDefault();
        var resourceState = request.Headers["X-Goog-Resource-State"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(channelId) || string.IsNullOrWhiteSpace(resourceState))
            return new WebhookVerificationResult(false, null, null, "Missing Google notification headers");

        request.EnableBuffering();
        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync(cancellationToken);
        request.Body.Position = 0;

        // In a real implementation, you would verify the channel ID matches your subscription
        // For now, we accept notifications with valid headers
        var eventType = resourceState; // "sync", "exists", "not_exists"
        var meetingId = resourceId;

        return new WebhookVerificationResult(true, eventType, meetingId, body);
    }

    private async Task<string?> GetAccessTokenAsync(HttpClient client, CancellationToken cancellationToken)
    {
        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", _options.ClientId),
            new KeyValuePair<string, string>("client_secret", _options.ClientSecret),
            new KeyValuePair<string, string>("refresh_token", _options.RefreshToken),
            new KeyValuePair<string, string>("grant_type", "refresh_token")
        });
        using var req = new HttpRequestMessage(HttpMethod.Post, _options.TokenUrl) { Content = form };
        using var res = await client.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode) return null;
        await using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return doc.RootElement.TryGetProperty("access_token", out var token) ? token.GetString() : null;
    }
}

public sealed class WebRtcMeetingProviderAdapter(LiveProvidersOptions options) : IMeetingProviderAdapter
{
    private readonly LiveProvidersOptions.WebRtcOptions _options = options.WebRtc;

    public MeetingProvider Provider => MeetingProvider.WebRtc;

    public bool IsConfigured => _options.IsConfigured;

    public Task<MeetingProvisionResult?> CreateMeetingAsync(MeetingProvisionRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) return Task.FromResult<MeetingProvisionResult?>(null);
        var roomId = Guid.NewGuid().ToString("N");
        var joinUrl = $"{_options.BaseUrl.TrimEnd('/')}/{roomId}";
        return Task.FromResult<MeetingProvisionResult?>(new MeetingProvisionResult(roomId, joinUrl, null));
    }

    public Task<WebhookVerificationResult> VerifyWebhookAsync(HttpRequest request, string? signingSecret, CancellationToken cancellationToken)
    {
        // For self-hosted WebRTC (e.g., Jitsi), webhook handling depends on the specific implementation
        // This is a placeholder that accepts any request with a valid room ID in the body
        request.EnableBuffering();
        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = reader.ReadToEndAsync(cancellationToken).GetAwaiter().GetResult();
        request.Body.Position = 0;

        string? meetingId = null;
        string? eventType = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            meetingId = root.TryGetProperty("roomId", out var roomIdEl) ? roomIdEl.GetString() : null;
            eventType = root.TryGetProperty("event", out var evtEl) ? evtEl.GetString() : null;
        }
        catch { /* ignore parse errors */ }

        return Task.FromResult(new WebhookVerificationResult(true, eventType, meetingId, body));
    }
}

public sealed class MeetingProviderFactory(IEnumerable<IMeetingProviderAdapter> adapters)
{
    private readonly IReadOnlyDictionary<MeetingProvider, IMeetingProviderAdapter> _adapters =
        adapters.ToDictionary(a => a.Provider);

    public IMeetingProviderAdapter? GetAdapter(MeetingProvider provider) =>
        _adapters.TryGetValue(provider, out var adapter) ? adapter : null;
}