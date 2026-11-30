using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

public sealed class EmailChannelProvider(
    IEmailSender emailSender,
    EmailTemplateService templateService,
    ILogger<EmailChannelProvider> logger) : INotificationChannelProvider
{
    public NotificationChannel Channel => NotificationChannel.Email;

    public async Task<string?> SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dispatch.RecipientEmail))
            throw new InvalidOperationException("Recipient has no email address on file.");

        var rendered = await templateService.RenderAsync(dispatch.TemplateKey, dispatch, cancellationToken);
        await emailSender.SendAsync(dispatch.RecipientEmail, rendered.Subject, rendered.BodyHtml, cancellationToken);
        logger.LogInformation("Email notification {Category} delivered to user {UserId}.", dispatch.Category, dispatch.UserId);
        return null;
    }
}

public sealed class SmsChannelProvider(
    IOptions<NotificationOptions> options,
    IHttpClientFactory httpClientFactory,
    ILogger<SmsChannelProvider> logger) : INotificationChannelProvider
{
    private readonly NotificationOptions _options = options.Value;

    public NotificationChannel Channel => NotificationChannel.Sms;

    public async Task<string?> SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dispatch.RecipientPhone))
            throw new InvalidOperationException("Recipient has no phone number on file.");

        var body = $"{dispatch.Title}: {dispatch.Message}";
        if (!string.Equals(_options.SmsProvider, "http", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(_options.SmsApiBaseUrl))
        {
            logger.LogInformation("SMS (log provider) dispatched for user {UserId} ({Category}).",
                dispatch.UserId, dispatch.Category);
            return "log-sms";
        }

        using var client = httpClientFactory.CreateClient("sms");
        using var response = await client.PostAsJsonAsync(_options.SmsApiBaseUrl, new
        {
            to = dispatch.RecipientPhone,
            sender = _options.SmsSenderId,
            message = body,
            apiKey = _options.SmsApiKey
        }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return "http-sms";
    }
}

public sealed class WebPushChannelProvider(
    IOptions<NotificationOptions> options,
    IHttpClientFactory httpClientFactory,
    ILogger<WebPushChannelProvider> logger) : INotificationChannelProvider
{
    private readonly NotificationOptions _options = options.Value;

    public NotificationChannel Channel => NotificationChannel.WebPush;

    public async Task<string?> SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken)
    {
        if (!string.Equals(_options.WebPushProvider, "http", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(_options.WebPushApiBaseUrl))
        {
            logger.LogInformation("Web push (log provider) for user {UserId}: {Title}", dispatch.UserId, dispatch.Title);
            return "log-webpush";
        }

        using var client = httpClientFactory.CreateClient("webpush");
        using var response = await client.PostAsJsonAsync(_options.WebPushApiBaseUrl, new
        {
            userId = dispatch.UserId.ToString(),
            title = dispatch.Title,
            body = dispatch.Message,
            url = dispatch.Link,
            apiKey = _options.WebPushApiKey
        }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return "http-webpush";
    }
}