namespace AlphaMedicalAcademy.Server.Auth;

public sealed class EmailDeliveryOptions
{
    public const string SectionName = "EmailDelivery";

    public string SmtpHost { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FromAddress { get; set; } = string.Empty;

    public string FromName { get; set; } = "Alpha Medical Academy";

    public string ClientBaseUrl { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SmtpHost)
        && SmtpPort is > 0 and <= 65535
        && !string.IsNullOrWhiteSpace(Username)
        && !string.IsNullOrWhiteSpace(Password)
        && !string.IsNullOrWhiteSpace(FromAddress)
        && Uri.TryCreate(ClientBaseUrl, UriKind.Absolute, out var clientUri)
        && (clientUri.Scheme == Uri.UriSchemeHttps
            || (clientUri.Scheme == Uri.UriSchemeHttp && clientUri.IsLoopback));
}
