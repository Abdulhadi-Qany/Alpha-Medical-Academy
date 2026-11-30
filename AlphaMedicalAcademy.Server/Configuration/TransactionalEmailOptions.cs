namespace AlphaMedicalAcademy.Server.Configuration;

// Named transactional email provider (e.g. SendGrid/Resend/SES-compatible HTTP API).
// When configured, it takes precedence over the SMTP sender.
public sealed class TransactionalEmailOptions
{
    public const string SectionName = "TransactionalEmail";

    public string Provider { get; set; } = "smtp";

    public string HttpEndpoint { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string FromAddress { get; set; } = string.Empty;

    public string FromName { get; set; } = "Alpha Medical Academy";

    public int TimeoutSeconds { get; set; } = 20;

    public bool IsConfigured => string.Equals(Provider, "http", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(HttpEndpoint)
        && Uri.TryCreate(HttpEndpoint, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && !string.IsNullOrWhiteSpace(ApiKey)
        && !string.IsNullOrWhiteSpace(FromAddress);
}