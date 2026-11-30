using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AlphaMedicalAcademy.Server.Services.Financial;

public sealed class ReceiptService(
    ApplicationDbContext dbContext,
    IOptions<FinancialOptions> financialOptions,
    IOptions<PaymentOptions> paymentOptions)
{
    private readonly FinancialOptions _financial = financialOptions.Value;

    public async Task<byte[]> GenerateReceiptPdfAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await dbContext.Invoices
            .Include(i => i.Lines)
                .ThenInclude(l => l.Course)
            .Include(i => i.Lines)
                .ThenInclude(l => l.MembershipPlan)
            .Include(i => i.Student)
            .Include(i => i.Organization)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new InvalidOperationException("Invoice not found.");

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Helvetica"));
                page.Header().Element(ComposeHeader);
                page.Content().Element(c => ComposeContent(c, invoice));
                page.Footer().Element(ComposeFooter);
            });
        });

        return document.GeneratePdf();
    }

    private void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text(_financial.CompanyName).Bold().FontSize(18).FontColor(Colors.Blue.Darken2);
                col.Item().Text(_financial.CompanyAddress).FontSize(9).FontColor(Colors.Grey.Darken1);
                if (!string.IsNullOrWhiteSpace(_financial.CompanyTaxId))
                    col.Item().Text($"Tax ID: {_financial.CompanyTaxId}").FontSize(9).FontColor(Colors.Grey.Darken1);
            });
            row.RelativeItem().AlignRight().Column(col =>
            {
                col.Item().Text("RECEIPT").Bold().FontSize(16).FontColor(Colors.Blue.Darken2);
                col.Item().Text($"Date: {DateTimeOffset.UtcNow:yyyy-MM-dd}").FontSize(9);
            });
        });
    }

    private void ComposeContent(IContainer container, Invoice invoice)
    {
        container.Column(col =>
        {
            col.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Medium);

            col.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text("Bill To:").Bold().FontSize(10);
                    c.Item().Text($"{invoice.Student?.FirstName} {invoice.Student?.LastName}".Trim()).FontSize(10);
                    c.Item().Text(invoice.Student?.Email ?? string.Empty).FontSize(9).FontColor(Colors.Grey.Darken1);
                });
                row.RelativeItem().AlignRight().Column(c =>
                {
                    c.Item().Text($"Invoice #: {invoice.InvoiceNumber}").Bold().FontSize(10);
                    c.Item().Text($"Date: {invoice.InvoiceDateUtc:yyyy-MM-dd}").FontSize(9);
                    c.Item().Text($"Due: {(invoice.DueDateUtc?.ToString("yyyy-MM-dd") ?? "N/A")}").FontSize(9);
                    c.Item().Text($"Status: {invoice.Status}").Bold().FontSize(9).FontColor(invoice.Status == InvoiceStatus.Paid ? Colors.Green.Darken2 : Colors.Orange.Darken2);
                });
            });

            col.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Medium);

            col.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                });

                table.Header(header =>
                {
                    header.Cell().Element(CellStyle).Text("Description").Bold();
                    header.Cell().Element(CellStyle).AlignRight().Text("Qty").Bold();
                    header.Cell().Element(CellStyle).AlignRight().Text("Unit Price").Bold();
                    header.Cell().Element(CellStyle).AlignRight().Text("Discount").Bold();
                    header.Cell().Element(CellStyle).AlignRight().Text("Total").Bold();
                });

                foreach (var line in invoice.Lines)
                {
                    table.Cell().Element(CellStyle).Text(line.Description);
                    table.Cell().Element(CellStyle).AlignRight().Text(line.Quantity.ToString());
                    table.Cell().Element(CellStyle).AlignRight().Text($"{line.UnitPrice:N2} {invoice.Currency}");
                    table.Cell().Element(CellStyle).AlignRight().Text($"{line.DiscountAmount:N2} {invoice.Currency}");
                    table.Cell().Element(CellStyle).AlignRight().Text($"{line.LineTotal:N2} {invoice.Currency}");
                }

                static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
            });

            col.Item().PaddingTop(10).AlignRight().Column(c =>
            {
                c.Item().Row(r =>
                {
                    r.RelativeItem();
                    r.RelativeItem().Text("Subtotal:").Bold();
                    r.RelativeItem().AlignRight().Text($"{invoice.Subtotal:N2} {invoice.Currency}");
                });
                if (invoice.DiscountAmount > 0)
                {
                    c.Item().Row(r =>
                    {
                        r.RelativeItem();
                        r.RelativeItem().Text("Discount:");
                        r.RelativeItem().AlignRight().Text($"-{invoice.DiscountAmount:N2} {invoice.Currency}");
                    });
                }
                c.Item().Row(r =>
                {
                    r.RelativeItem();
                    r.RelativeItem().Text("Tax:");
                    r.RelativeItem().AlignRight().Text($"{invoice.TaxAmount:N2} {invoice.Currency}");
                });
                c.Item().Row(r =>
                {
                    r.RelativeItem();
                    r.RelativeItem().Text("Total:").Bold().FontSize(11);
                    r.RelativeItem().AlignRight().Text($"{invoice.TotalAmount:N2} {invoice.Currency}").Bold().FontSize(11);
                });
                if (invoice.PaidAmount > 0)
                {
                    c.Item().PaddingTop(5).Row(r =>
                    {
                        r.RelativeItem();
                        r.RelativeItem().Text("Paid:").Bold();
                        r.RelativeItem().AlignRight().Text($"{invoice.PaidAmount:N2} {invoice.Currency}").FontColor(Colors.Green.Darken2);
                    });
                }
                if (invoice.RefundedAmount > 0)
                {
                    c.Item().Row(r =>
                    {
                        r.RelativeItem();
                        r.RelativeItem().Text("Refunded:");
                        r.RelativeItem().AlignRight().Text($"{invoice.RefundedAmount:N2} {invoice.Currency}").FontColor(Colors.Red.Darken2);
                    });
                }
            });

            if (!string.IsNullOrWhiteSpace(invoice.Notes))
            {
                col.Item().PaddingTop(20).Column(c =>
                {
                    c.Item().Text("Notes:").Bold();
                    c.Item().Text(invoice.Notes).FontSize(9).FontColor(Colors.Grey.Darken1);
                });
            }

            if (!string.IsNullOrWhiteSpace(invoice.PaymentReference))
            {
                col.Item().PaddingTop(10).Text($"Payment Reference: {invoice.PaymentReference}").FontSize(9).FontColor(Colors.Grey.Darken1);
            }
        });
    }

    private void ComposeFooter(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Text(_financial.ReceiptFooterText).FontSize(8).FontColor(Colors.Grey.Darken1);
            row.RelativeItem().AlignRight().Text($"Generated on {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss} UTC").FontSize(8).FontColor(Colors.Grey.Darken1);
        });
    }
}