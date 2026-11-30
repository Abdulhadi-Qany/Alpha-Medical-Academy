using AlphaMedicalAcademy.Server.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/webhooks")]
[AllowAnonymous]
public sealed class PaymentWebhooksController(PaymentProcessingService processingService) : ControllerBase
{
    [HttpPost("{provider}")]
    public async Task<IActionResult> Receive(string provider, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var rawPayload = await reader.ReadToEndAsync(cancellationToken);

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in Request.Headers)
            headers[header.Key] = header.Value.ToString();

        var processed = await processingService.HandleWebhookAsync(provider, rawPayload, headers, cancellationToken);
        if (!processed)
            return BadRequest(new { error = "Invalid webhook signature." });
        return Ok(new { received = true });
    }
}