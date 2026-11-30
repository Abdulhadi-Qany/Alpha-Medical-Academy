using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AlphaMedicalAcademy.Server.Services.Financial;

public sealed class FinancialReportsService(ApplicationDbContext dbContext)
{
    static FinancialReportsService()
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    public async Task<FinancialReportData> GetReportAsync(FinancialReportFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.Invoices
            .Include(i => i.Student)
            .Include(i => i.Organization)
            .Include(i => i.Lines)
            .Include(i => i.Refunds)
            .AsQueryable();

        if (filter.StudentId.HasValue) query = query.Where(i => i.StudentUserId == filter.StudentId.Value);
        if (filter.OrganizationId.HasValue) query = query.Where(i => i.OrganizationId == filter.OrganizationId.Value);
        if (filter.CourseId.HasValue) query = query.Where(i => i.Lines.Any(l => l.CourseId == filter.CourseId.Value));
        if (filter.Status.HasValue) query = query.Where(i => i.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) query = query.Where(i => i.InvoiceDateUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(i => i.InvoiceDateUtc <= filter.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search)) query = query.Where(i => i.InvoiceNumber.Contains(filter.Search!) || i.Student!.Email.Contains(filter.Search!));

        var invoices = await query
            .OrderByDescending(i => i.InvoiceDateUtc)
            .ToListAsync(cancellationToken);

        return new FinancialReportData(filter, invoices, DateTimeOffset.UtcNow);
    }

    public async Task<byte[]> ExportCsvAsync(FinancialReportData data, CancellationToken cancellationToken)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Invoice Number,Date,Student,Organization,Status,Currency,Subtotal,Discount,Tax,Total,Paid,Refunded,Payment Reference");

        foreach (var inv in data.Invoices)
        {
            var student = $"{inv.Student?.FirstName} {inv.Student?.LastName}".Trim();
            var org = inv.Organization?.Name ?? "";
            sb.AppendLine($"{inv.InvoiceNumber},{inv.InvoiceDateUtc:yyyy-MM-dd},{EscapeCsv(student)},{EscapeCsv(org)},{inv.Status},{inv.Currency},{inv.Subtotal:N2},{inv.DiscountAmount:N2},{inv.TaxAmount:N2},{inv.TotalAmount:N2},{inv.PaidAmount:N2},{inv.RefundedAmount:N2},{EscapeCsv(inv.PaymentReference ?? "")}");
        }

        return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportPdfAsync(FinancialReportData data, CancellationToken cancellationToken)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Helvetica"));
                page.Header().Element(c => ComposeHeader(c, data));
                page.Content().Element(c => ComposeTable(c, data));
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"Page ").FontSize(8);
                    text.CurrentPageNumber().FontSize(8);
                    text.Span(" of ").FontSize(8);
                    text.TotalPages().FontSize(8);
                });
            });
        });

        return document.GeneratePdf();
    }

    public async Task<byte[]> ExportExcelAsync(FinancialReportData data, CancellationToken cancellationToken)
    {
        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("Financial Report");

        ws.Cells[1, 1].Value = "Invoice Number";
        ws.Cells[1, 2].Value = "Date";
        ws.Cells[1, 3].Value = "Student";
        ws.Cells[1, 4].Value = "Organization";
        ws.Cells[1, 5].Value = "Status";
        ws.Cells[1, 6].Value = "Currency";
        ws.Cells[1, 7].Value = "Subtotal";
        ws.Cells[1, 8].Value = "Discount";
        ws.Cells[1, 9].Value = "Tax";
        ws.Cells[1, 10].Value = "Total";
        ws.Cells[1, 11].Value = "Paid";
        ws.Cells[1, 12].Value = "Refunded";
        ws.Cells[1, 13].Value = "Payment Reference";

        for (int i = 0; i < data.Invoices.Count; i++)
        {
            var inv = data.Invoices[i];
            var row = i + 2;
            var student = $"{inv.Student?.FirstName} {inv.Student?.LastName}".Trim();
            var org = inv.Organization?.Name ?? "";
            ws.Cells[row, 1].Value = inv.InvoiceNumber;
            ws.Cells[row, 2].Value = inv.InvoiceDateUtc.ToString("yyyy-MM-dd");
            ws.Cells[row, 3].Value = student;
            ws.Cells[row, 4].Value = org;
            ws.Cells[row, 5].Value = inv.Status.ToString();
            ws.Cells[row, 6].Value = inv.Currency;
            ws.Cells[row, 7].Value = inv.Subtotal;
            ws.Cells[row, 8].Value = inv.DiscountAmount;
            ws.Cells[row, 9].Value = inv.TaxAmount;
            ws.Cells[row, 10].Value = inv.TotalAmount;
            ws.Cells[row, 11].Value = inv.PaidAmount;
            ws.Cells[row, 12].Value = inv.RefundedAmount;
            ws.Cells[row, 13].Value = inv.PaymentReference ?? "";
        }

        ws.Cells[ws.Dimension.Address].AutoFitColumns();
        return package.GetAsByteArray();
    }

    private void ComposeHeader(IContainer container, FinancialReportData data)
    {
        container.Column(col =>
        {
            col.Item().Text("Financial Report").Bold().FontSize(16).FontColor(Colors.Blue.Darken2);
            col.Item().Text($"Generated: {data.GeneratedAtUtc:yyyy-MM-dd HH:mm:ss} UTC").FontSize(9).FontColor(Colors.Grey.Darken1);
            var fromStr = data.Filter.FromDate?.ToString("yyyy-MM-dd") ?? "N/A";
            var toStr = data.Filter.ToDate?.ToString("yyyy-MM-dd") ?? "N/A";
            col.Item().Text($"Period: {fromStr} to {toStr}").FontSize(9).FontColor(Colors.Grey.Darken1);
            col.Item().Text($"Records: {data.Invoices.Count}").FontSize(9).FontColor(Colors.Grey.Darken1);
            col.Item().PaddingTop(5).LineHorizontal(1).LineColor(Colors.Grey.Medium);
        });
    }

    private void ComposeTable(IContainer container, FinancialReportData data)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(0.8f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1);
            });

            table.Header(header =>
            {
                header.Cell().Element(CellStyle).Text("Invoice #").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Date").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Student").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Organization").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Status").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Currency").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Total").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Paid").Bold().FontSize(8);
                header.Cell().Element(CellStyle).Text("Refunded").Bold().FontSize(8);
            });

            foreach (var inv in data.Invoices)
            {
                var student = $"{inv.Student?.FirstName} {inv.Student?.LastName}".Trim();
                var org = inv.Organization?.Name ?? "";
                table.Cell().Element(CellStyle).Text(inv.InvoiceNumber).FontSize(8);
                table.Cell().Element(CellStyle).Text(inv.InvoiceDateUtc.ToString("yyyy-MM-dd")).FontSize(8);
                table.Cell().Element(CellStyle).Text(student).FontSize(8);
                table.Cell().Element(CellStyle).Text(org).FontSize(8);
                table.Cell().Element(CellStyle).Text(inv.Status.ToString()).FontSize(8);
                table.Cell().Element(CellStyle).Text(inv.Currency).FontSize(8);
                table.Cell().Element(CellStyle).Text($"{inv.TotalAmount:N2}").FontSize(8);
                table.Cell().Element(CellStyle).Text($"{inv.PaidAmount:N2}").FontSize(8);
                table.Cell().Element(CellStyle).Text($"{inv.RefundedAmount:N2}").FontSize(8);
            }

            static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(4);
        });
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}

public sealed record FinancialReportFilter(
    Guid? StudentId = null,
    Guid? OrganizationId = null,
    Guid? CourseId = null,
    string? PaymentMethod = null,
    InvoiceStatus? Status = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    string? Search = null);

public sealed record FinancialReportData(
    FinancialReportFilter Filter,
    List<Invoice> Invoices,
    DateTimeOffset GeneratedAtUtc);