using Microsoft.Extensions.Options;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace AlphaMedicalAcademy.Server.Auth;

public sealed class TwilioSmsSender(IOptions<SmsDeliveryOptions> options, ILogger<TwilioSmsSender> logger) : ISmsSender
{
    private readonly SmsDeliveryOptions settings = options.Value;

    public async Task SendAsync(string recipient, string body, CancellationToken cancellationToken)
    {
        if (!settings.IsConfigured)
            throw new SmsDeliveryException("SMS delivery is not configured. Configure SmsDelivery Twilio settings before sending account messages.");

        try
        {
            TwilioClient.Init(settings.AccountSid, settings.AuthToken);

            var message = await MessageResource.CreateAsync(
                to: new PhoneNumber(recipient),
                from: new PhoneNumber(settings.FromNumber),
                body: body
            );

            if (message.ErrorCode != null)
            {
                logger.LogError("SMS delivery failed: {ErrorCode} - {ErrorMessage}", message.ErrorCode, message.ErrorMessage);
                throw new SmsDeliveryException($"SMS delivery failed: {message.ErrorMessage}");
            }
        }
        catch (SmsDeliveryException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "SMS delivery failed.");
            throw new SmsDeliveryException("SMS delivery failed. Check the configured Twilio service and try again.", exception);
        }
    }
}