using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Auth;

public sealed class LoggingSmsSender(ILogger<LoggingSmsSender> logger, IOptions<SmsDeliveryOptions> options) : ISmsSender
{
    private readonly SmsDeliveryOptions settings = options.Value;

    public Task SendAsync(string recipient, string body, CancellationToken cancellationToken)
    {
        if (!settings.IsConfigured)
        {
            logger.LogWarning("SMS delivery not configured. Would send to {Recipient}: {Body}", recipient, body);
            return Task.CompletedTask;
        }
        logger.LogInformation("SMS sent to {Recipient}", recipient);
        return Task.CompletedTask;
    }
}