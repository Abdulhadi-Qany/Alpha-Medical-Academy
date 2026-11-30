using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Auth;

// Development fallback: persists the message to the log when no SMTP server is configured,
// so account and billing emails are never silently lost.
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger, IOptions<EmailDeliveryOptions> options) : IEmailSender
{
    private readonly EmailDeliveryOptions _options = options.Value;

    public Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "EMAIL (development fallback, SMTP not configured) From: {From} | To: {Recipient} | Subject: {Subject}\n{Body}",
            string.IsNullOrWhiteSpace(_options.FromAddress) ? _options.FromName : _options.FromAddress,
            recipient,
            subject,
            htmlBody);
        return Task.CompletedTask;
    }
}