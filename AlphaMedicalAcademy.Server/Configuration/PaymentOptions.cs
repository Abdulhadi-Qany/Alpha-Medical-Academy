namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class PaymentOptions
{
    public string DefaultCurrency { get; set; } = "USD";

    // Tax applied to the order subtotal (percentage). 0 disables tax.
    public decimal TaxRatePercent { get; set; }

    public string StripeSecretKey { get; set; } = string.Empty;

    public string StripeWebhookSecret { get; set; } = string.Empty;

    public string PayPalClientId { get; set; } = string.Empty;

    public string PayPalClientSecret { get; set; } = string.Empty;

    public string PayPalWebhookId { get; set; } = string.Empty;

    public string ManualBankName { get; set; } = "Alpha Medical Academy";

    public string ManualBankAccount { get; set; } = string.Empty;

    public string ManualInstructions { get; set; } =
        "Contact the academy finance office with your order number to complete the bank transfer.";

    public bool IsStripeConfigured => !string.IsNullOrWhiteSpace(StripeSecretKey);

    public bool IsPayPalConfigured => !string.IsNullOrWhiteSpace(PayPalClientId) && !string.IsNullOrWhiteSpace(PayPalClientSecret);

    // HesabPay (Afghanistan) hosted-checkout integration.
    public string HesabPayApiKey { get; set; } = string.Empty;

    // Base API URL, e.g. https://api-sandbox.hesab.com or https://api.hesab.com
    public string HesabPayBaseUrl { get; set; } = "https://api-sandbox.hesab.com";

    // Base URL used to build hosted-checkout redirect URLs (defaults to ClientBaseUrl).
    public string? HesabPayRedirectBaseUrl { get; set; }

    // Encrypted receiver wallet PIN required by the HesabPay refund endpoint (full refunds only).
    public string HesabPayRefundPinEncrypted { get; set; } = string.Empty;

    public bool IsHesabPayConfigured => !string.IsNullOrWhiteSpace(HesabPayApiKey);
}