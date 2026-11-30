using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;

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
}

public sealed class MeetingProviderFactory(IEnumerable<IMeetingProviderAdapter> adapters)
{
    private readonly IReadOnlyDictionary<MeetingProvider, IMeetingProviderAdapter> _adapters =
        adapters.ToDictionary(a => a.Provider);

    public IMeetingProviderAdapter? GetAdapter(MeetingProvider provider) =>
        _adapters.TryGetValue(provider, out var adapter) ? adapter : null;
}