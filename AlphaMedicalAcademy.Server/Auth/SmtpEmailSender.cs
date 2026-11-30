using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Auth;

public sealed class SmtpEmailSender(IOptions<EmailDeliveryOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailDeliveryOptions settings = options.Value;

    public async Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        if (!settings.IsConfigured)
            throw new EmailDeliveryException("Email delivery is not configured. Configure EmailDelivery SMTP settings before sending account messages.");

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(settings.FromAddress, settings.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(recipient));
            using var client = new SmtpClient(settings.SmtpHost, settings.SmtpPort)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(settings.Username, settings.Password),
                Timeout = 15000
            };
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            await client.SendMailAsync(message, linkedCancellation.Token);
        }
        catch (EmailDeliveryException)
        {
            throw;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Account email delivery timed out.");
            throw new EmailDeliveryException("Email delivery timed out. Check the configured SMTP service and try again.", exception);
        }
        catch (Exception exception) when (exception is SmtpException or FormatException or InvalidOperationException)
        {
            logger.LogError(exception, "Account email delivery failed.");
            throw new EmailDeliveryException("Email delivery failed. Check the configured SMTP service and try again.", exception);
        }
    }
}
