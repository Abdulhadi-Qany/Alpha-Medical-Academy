using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Payments;

public sealed record PaymentIntentRequest(
    Guid OrderId,
    string OrderNumber,
    decimal Amount,
    string Currency,
    string IdempotencyKey,
    string? ReturnUrl,
    string? CustomerEmail);

public sealed record PaymentIntentResult(
    string Provider,
    string? ProviderReference,
    PaymentStatus Status,
    string? ClientSecret,
    string? Instructions,
    bool RequiresAction,
    string? CheckoutUrl = null);

public sealed record RefundRequest(
    Guid TransactionId,
    string ProviderReference,
    decimal Amount,
    string Currency,
    string IdempotencyKey);

public sealed record RefundResult(bool Succeeded, string? ProviderReference, string? Error);

// Outcome of verifying an inbound webhook: validity plus the idempotency key and event type extracted from it.
public sealed record WebhookVerification(bool IsValid, string? EventId, string? EventType);

public sealed class PaymentProviderNotConfiguredException(string provider)
    : Exception($"The {provider} payment provider is not configured. Set its credentials and regional support before use.")
{
    public string Provider { get; } = provider;
}

public interface IPaymentGateway
{
    string Name { get; }

    bool IsConfigured { get; }

    Task<PaymentIntentResult> CreateIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken);

    Task<PaymentStatus> GetStatusAsync(string providerReference, CancellationToken cancellationToken);

    Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken);

    // Verifies a signed webhook and returns its idempotency key/event type. Never trusts the payload alone.
    Task<WebhookVerification> VerifyWebhookAsync(string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken);
}

// Functional provider that requires no external credentials: bank transfer / manual verification.
public sealed class ManualPaymentGateway(IOptions<PaymentOptions> options) : IPaymentGateway
{
    private readonly PaymentOptions _options = options.Value;

    public string Name => "Manual";

    public bool IsConfigured => true;

    public Task<PaymentIntentResult> CreateIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken)
    {
        var instructions = $"Bank: {_options.ManualBankName}. Account: {_options.ManualBankAccount}. {_options.ManualInstructions}";
        var result = new PaymentIntentResult(Name, $"MANUAL-{request.OrderNumber}", PaymentStatus.Pending,
            ClientSecret: null, Instructions: instructions, RequiresAction: true);
        return Task.FromResult(result);
    }

    public Task<PaymentStatus> GetStatusAsync(string providerReference, CancellationToken cancellationToken)
        => Task.FromResult(PaymentStatus.Pending);

    public Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken)
        => Task.FromResult(new RefundResult(true, $"MANUAL-REFUND-{request.TransactionId:N}", null));

    public Task<WebhookVerification> VerifyWebhookAsync(string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
        => Task.FromResult(new WebhookVerification(false, null, null));
}

// Prepared stub. Honest about availability: unusable until credentials are configured.
public sealed class StripePaymentGateway(IOptions<PaymentOptions> options) : IPaymentGateway
{
    private readonly PaymentOptions _options = options.Value;

    public string Name => "Stripe";

    public bool IsConfigured => _options.IsStripeConfigured;

    public Task<PaymentIntentResult> CreateIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) throw new PaymentProviderNotConfiguredException(Name);
        throw new NotSupportedException("Stripe intent creation requires the Stripe server SDK to be wired.");
    }

    public Task<PaymentStatus> GetStatusAsync(string providerReference, CancellationToken cancellationToken)
        => throw new PaymentProviderNotConfiguredException(Name);

    public Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken)
        => throw new PaymentProviderNotConfiguredException(Name);

    public Task<WebhookVerification> VerifyWebhookAsync(string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        var valid = WebhookSignatureVerifier.Verify(_options.StripeWebhookSecret, rawPayload, headers, out var eventId, out var eventType);
        return Task.FromResult(new WebhookVerification(valid, eventId, eventType));
    }
}

// Prepared stub for PayPal (uses a different signature scheme; verified via PayPal's API in a full integration).
public sealed class PayPalPaymentGateway(IOptions<PaymentOptions> options) : IPaymentGateway
{
    private readonly PaymentOptions _options = options.Value;

    public string Name => "PayPal";

    public bool IsConfigured => _options.IsPayPalConfigured;

    public Task<PaymentIntentResult> CreateIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) throw new PaymentProviderNotConfiguredException(Name);
        throw new NotSupportedException("PayPal order creation requires the PayPal server SDK to be wired.");
    }

    public Task<PaymentStatus> GetStatusAsync(string providerReference, CancellationToken cancellationToken)
        => throw new PaymentProviderNotConfiguredException(Name);

    public Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken)
        => throw new PaymentProviderNotConfiguredException(Name);

    public Task<WebhookVerification> VerifyWebhookAsync(string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        var valid = WebhookSignatureVerifier.Verify(_options.PayPalWebhookId, rawPayload, headers, out var eventId, out var eventType);
        return Task.FromResult(new WebhookVerification(valid, eventId, eventType));
    }
}

// HesabPay (Afghanistan) hosted-checkout gateway. Sessions are created server-side; the customer is redirected
// to the returned hosted URL and the webhook is the authoritative status source.
public sealed class HesabPayPaymentGateway(
    IHttpClientFactory httpClientFactory,
    IOptions<PaymentOptions> options,
    IOptions<ApplicationFoundationOptions> foundation) : IPaymentGateway
{
    private readonly PaymentOptions _options = options.Value;
    private readonly ApplicationFoundationOptions _foundation = foundation.Value;

    public string Name => "HesabPay";

    public bool IsConfigured => _options.IsHesabPayConfigured;

    private string BaseUrl => _options.HesabPayBaseUrl.TrimEnd('/');

    public async Task<PaymentIntentResult> CreateIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) throw new PaymentProviderNotConfiguredException(Name);

        var configuredBase = string.IsNullOrWhiteSpace(_options.HesabPayRedirectBaseUrl)
            ? _foundation.ClientBaseUrl
            : _options.HesabPayRedirectBaseUrl;
        if (string.IsNullOrWhiteSpace(configuredBase)) configuredBase = "https://localhost:48840";
        var redirectBase = configuredBase.TrimEnd('/');
        var success = $"{redirectBase}/payments/return?order={Uri.EscapeDataString(request.OrderNumber)}&status=success";
        var failure = $"{redirectBase}/payments/return?order={Uri.EscapeDataString(request.OrderNumber)}&status=failure";

        var body = new Dictionary<string, object?>
        {
            ["user_id"] = request.OrderNumber,
            ["items"] = new[]
            {
                new Dictionary<string, object?>
                {
                    ["id"] = request.OrderNumber,
                    ["name"] = $"Order {request.OrderNumber}",
                    ["price"] = request.Amount
                }
            },
            ["redirect_success_url"] = success,
            ["redirect_failure_url"] = failure
        };
        if (!string.IsNullOrWhiteSpace(request.CustomerEmail)) body["email"] = request.CustomerEmail;

        var http = httpClientFactory.CreateClient("HesabPay");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/api/v1/payment/create-session")
        {
            Content = JsonContent.Create(body)
        };
        httpRequest.Headers.TryAddWithoutValidation("Authorization", $"API-KEY {_options.HesabPayApiKey}");

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"HesabPay create-session failed ({(int)response.StatusCode}): {json}");

        string? sessionId = null;
        string? url = null;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            sessionId = GetString(root, "session_id", "sessionId");
            url = GetString(root, "url", "checkout_url", "payment_url");
        }
        catch (JsonException)
        {
            throw new InvalidOperationException($"HesabPay create-session returned an unreadable response: {json}");
        }

        if (string.IsNullOrWhiteSpace(url))
            throw new InvalidOperationException($"HesabPay create-session did not return a hosted checkout URL: {json}");

        return new PaymentIntentResult(Name, sessionId, PaymentStatus.Pending,
            ClientSecret: null, Instructions: null, RequiresAction: true, CheckoutUrl: url);
    }

    public async Task<PaymentStatus> GetStatusAsync(string providerReference, CancellationToken cancellationToken)
    {
        if (!IsConfigured) throw new PaymentProviderNotConfiguredException(Name);

        var http = httpClientFactory.CreateClient("HesabPay");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get,
            $"{BaseUrl}/api/v1/hesab/get/transaction-detail/{Uri.EscapeDataString(providerReference)}");
        httpRequest.Headers.TryAddWithoutValidation("Authorization", $"API-KEY {_options.HesabPayApiKey}");

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return PaymentStatus.Failed;
        if (!response.IsSuccessStatusCode) return PaymentStatus.Pending;

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.TryGetProperty("data", out var data)
                && data.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.Number)
            {
                return status.GetInt32() switch
                {
                    1 => PaymentStatus.Succeeded,
                    2 => PaymentStatus.Failed,
                    _ => PaymentStatus.Pending
                };
            }
        }
        catch (JsonException) { }

        return PaymentStatus.Pending;
    }

    public async Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken)
    {
        if (!IsConfigured) throw new PaymentProviderNotConfiguredException(Name);

        // HesabPay refunds the full original amount only, and requires the encrypted receiver wallet PIN.
        if (string.IsNullOrWhiteSpace(_options.HesabPayRefundPinEncrypted))
            return new RefundResult(false, null, "HesabPay refunds require a configured encrypted receiver wallet PIN (HesabPayRefundPinEncrypted).");

        var body = new Dictionary<string, object?>
        {
            ["hesab_transaction_id"] = request.ProviderReference,
            ["pin"] = _options.HesabPayRefundPinEncrypted
        };

        var http = httpClientFactory.CreateClient("HesabPay");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/api/v1/hesab/refund/transaction")
        {
            Content = JsonContent.Create(body)
        };
        httpRequest.Headers.TryAddWithoutValidation("Authorization", $"API-KEY {_options.HesabPayApiKey}");

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            return new RefundResult(false, null, $"HesabPay refund failed ({(int)response.StatusCode}): {json}");

        string? refundId = null;
        string? message = null;
        bool success = false;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            success = root.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;
            refundId = GetString(root, "transaction_id");
            message = GetString(root, "message");
        }
        catch (JsonException)
        {
            return new RefundResult(false, null, $"HesabPay refund returned an unreadable response: {json}");
        }

        return success
            ? new RefundResult(true, refundId, null)
            : new RefundResult(false, null, message ?? "HesabPay rejected the refund.");
    }

    public async Task<WebhookVerification> VerifyWebhookAsync(string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        if (!IsConfigured) return new WebhookVerification(false, null, null);

        string? signature = null;
        string? timestamp = null;
        try
        {
            using var document = JsonDocument.Parse(rawPayload);
            var root = document.RootElement;
            signature = GetString(root, "signature");
            timestamp = GetString(root, "timestamp");
            if (timestamp is null && root.TryGetProperty("timestamp", out var t) && t.ValueKind == JsonValueKind.Number)
                timestamp = t.ToString();
        }
        catch (JsonException)
        {
            return new WebhookVerification(false, null, null);
        }

        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(timestamp))
            return new WebhookVerification(false, null, null);

        var http = httpClientFactory.CreateClient("HesabPay");
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/api/v1/hesab/webhooks/verify-signature")
        {
            Content = JsonContent.Create(new { signature, timestamp })
        };
        httpRequest.Headers.TryAddWithoutValidation("Authorization", $"API-KEY {_options.HesabPayApiKey}");

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) return new WebhookVerification(false, null, null);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        bool verified = false;
        try
        {
            using var verification = JsonDocument.Parse(json);
            verified = verification.RootElement.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return new WebhookVerification(false, null, null);
        }

        if (!verified) return new WebhookVerification(false, null, null);

        // A fresh signature does not mean a new payment: use the stable transaction id as the dedupe key.
        string? eventId = null;
        string? eventType = null;
        try
        {
            using var payload = JsonDocument.Parse(rawPayload);
            var root = payload.RootElement;
            eventId = GetString(root, "transaction_id", "session_id");
            eventType = GetString(root, "event", "event_type", "status");
        }
        catch (JsonException) { }

        return new WebhookVerification(true, eventId, eventType);
    }

    private static string? GetString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
            if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                return value.GetString();
        return null;
    }
}

public static class WebhookSignatureVerifier
{
    // Stripe-style "t=timestamp,v1=signature" HMAC-SHA256 over "{t}.{payload}".
    public static bool Verify(string secret, string rawPayload, IReadOnlyDictionary<string, string> headers, out string? eventId, out string? eventType)
    {
        eventId = null;
        eventType = null;
        if (string.IsNullOrEmpty(secret)) return false;

        headers.TryGetValue("stripe-signature", out var signatureHeader);
        if (string.IsNullOrWhiteSpace(signatureHeader)) signatureHeader = headers.GetValueOrDefault("x-signature");

        var timestamp = string.Empty;
        var provided = string.Empty;
        if (!string.IsNullOrWhiteSpace(signatureHeader))
        {
            foreach (var part in signatureHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var kv = part.Split('=', 2);
                if (kv.Length != 2) continue;
                if (kv[0] == "t") timestamp = kv[1];
                else if (kv[0] == "v1") provided = kv[1];
            }
        }

        if (timestamp.Length == 0 || provided.Length == 0) return false;

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{timestamp}.{rawPayload}"))).ToLowerInvariant();
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(provided.ToLowerInvariant())))
            return false;

        headers.TryGetValue("stripe-event-id", out var id);
        eventId = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
        eventType = ExtractEventType(rawPayload) ?? "unknown";
        return true;
    }

    private static string? ExtractEventType(string rawPayload)
    {
        try
        {
            using var document = JsonDocument.Parse(rawPayload);
            if (document.RootElement.TryGetProperty("type", out var type)) return type.GetString();
            if (document.RootElement.TryGetProperty("event_type", out var eventType)) return eventType.GetString();
        }
        catch { }
        return null;
    }
}

public sealed class PaymentGatewayFactory(IEnumerable<IPaymentGateway> gateways)
{
    public IPaymentGateway Resolve(string? providerOrMethod)
    {
        var key = (providerOrMethod ?? "Manual").Trim();
        var gateway = gateways.FirstOrDefault(g => string.Equals(g.Name, key, StringComparison.OrdinalIgnoreCase));
        if (gateway is null)
            gateway = gateways.FirstOrDefault(g => string.Equals(g.Name, "Manual", StringComparison.OrdinalIgnoreCase));
        return gateway ?? throw new InvalidOperationException("No payment gateway is available.");
    }

    public IReadOnlyList<IPaymentGateway> All => gateways.ToList();
}