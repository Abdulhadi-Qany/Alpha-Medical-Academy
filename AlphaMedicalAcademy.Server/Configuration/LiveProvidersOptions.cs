namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class LiveProvidersOptions
{
    public ZoomOptions Zoom { get; set; } = new();
    public TeamsOptions MicrosoftTeams { get; set; } = new();
    public GoogleMeetOptions GoogleMeet { get; set; } = new();
    public WebRtcOptions WebRtc { get; set; } = new();

    public sealed class ZoomOptions
    {
        public string AccountId { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string ApiBaseUrl { get; set; } = "https://api.zoom.us/v2";
        public bool IsConfigured => !string.IsNullOrWhiteSpace(AccountId)
            && !string.IsNullOrWhiteSpace(ClientId)
            && !string.IsNullOrWhiteSpace(ClientSecret);
    }

    public sealed class TeamsOptions
    {
        public string TenantId { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string OrganizerUserPrincipalName { get; set; } = string.Empty;
        public string GraphBaseUrl { get; set; } = "https://graph.microsoft.com/v1.0";
        public bool IsConfigured => !string.IsNullOrWhiteSpace(TenantId)
            && !string.IsNullOrWhiteSpace(ClientId)
            && !string.IsNullOrWhiteSpace(ClientSecret)
            && !string.IsNullOrWhiteSpace(OrganizerUserPrincipalName);
    }

    public sealed class GoogleMeetOptions
    {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public string CalendarId { get; set; } = "primary";
        public string ApiBaseUrl { get; set; } = "https://www.googleapis.com/calendar/v3";
        public string TokenUrl { get; set; } = "https://oauth2.googleapis.com/token";
        public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId)
            && !string.IsNullOrWhiteSpace(ClientSecret)
            && !string.IsNullOrWhiteSpace(RefreshToken);
    }

    public sealed class WebRtcOptions
    {
        // Base URL of a self-hosted WebRTC service (e.g. Jitsi Meet) used to build real room links.
        public string BaseUrl { get; set; } = string.Empty;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl);
    }
}