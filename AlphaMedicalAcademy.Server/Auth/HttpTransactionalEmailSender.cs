using AlphaMedicalAcademy.Server.Configuration;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Auth;

// Sends transactional email through a named HTTP provider (SendGrid/Resend/SES-compatible).
public sealed class HttpTransactionalEmailSender(
    IOptions<TransactionalEmailOptions> options,
    IHttpClientFactory httpClientFactory,
    ILogger<HttpTransactionalEmailSender> logger) : IEmailSender
{
    private readonly TransactionalEmailOptions _options = options.Value;

    public async Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient("transactional-email");
        using var response = await client.PostAsJsonAsync(_options.HttpEndpoint, new
        {
            from = _options.FromAddress,
            fromName = _options.FromName,
            to = recipient,
            subject,
            html = htmlBody,
            apiKey = _options.ApiKey
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Transactional email provider {Provider} returned {Status}.",
                _options.Provider, (int)response.StatusCode);
            throw new EmailDeliveryException($"Transactional email provider returned {(int)response.StatusCode}.");
        }
    }
}