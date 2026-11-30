namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class FinancialOptions
{
    public const string SectionName = "Financials";

    public string DefaultCurrency { get; set; } = "USD";
    public decimal TaxRatePercent { get; set; } = 0m;
    public string InvoiceNumberPrefix { get; set; } = "INV";
    public int InvoiceNumberLength { get; set; } = 8;
    public int InvoiceDueDays { get; set; } = 30;
    public bool AutoGenerateReceipts { get; set; } = true;
    public string CompanyName { get; set; } = "Alpha Medical Academy";
    public string CompanyAddress { get; set; } = string.Empty;
    public string CompanyTaxId { get; set; } = string.Empty;
    public string ReceiptFooterText { get; set; } = string.Empty;
}