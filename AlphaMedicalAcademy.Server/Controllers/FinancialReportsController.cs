using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Financial;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/financial/reports")]
[Authorize(Policy = "finance.view")]
public sealed class FinancialReportsController(FinancialReportsService reports) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? organizationId,
        [FromQuery] Guid? courseId,
        [FromQuery] string? paymentMethod,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var filter = new FinancialReportFilter(studentId, organizationId, courseId, paymentMethod, status, fromDate, toDate, search);
        var data = await reports.GetReportAsync(filter, cancellationToken);
        return Ok(new { filter = data.Filter, invoices = data.Invoices, generatedAt = data.GeneratedAtUtc });
    }

    [HttpGet("export/csv")]
    [Authorize(Policy = "finance.export")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? organizationId,
        [FromQuery] Guid? courseId,
        [FromQuery] string? paymentMethod,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var filter = new FinancialReportFilter(studentId, organizationId, courseId, paymentMethod, status, fromDate, toDate, search);
        var data = await reports.GetReportAsync(filter, cancellationToken);
        var csv = await reports.ExportCsvAsync(data, cancellationToken);
        return File(csv, "text/csv", $"financial-report-{DateTimeOffset.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("export/excel")]
    [Authorize(Policy = "finance.export")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? organizationId,
        [FromQuery] Guid? courseId,
        [FromQuery] string? paymentMethod,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var filter = new FinancialReportFilter(studentId, organizationId, courseId, paymentMethod, status, fromDate, toDate, search);
        var data = await reports.GetReportAsync(filter, cancellationToken);
        var excel = await reports.ExportExcelAsync(data, cancellationToken);
        return File(excel, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"financial-report-{DateTimeOffset.UtcNow:yyyyMMdd}.xlsx");
    }

    [HttpGet("export/pdf")]
    [Authorize(Policy = "finance.export")]
    public async Task<IActionResult> ExportPdf(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? organizationId,
        [FromQuery] Guid? courseId,
        [FromQuery] string? paymentMethod,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var filter = new FinancialReportFilter(studentId, organizationId, courseId, paymentMethod, status, fromDate, toDate, search);
        var data = await reports.GetReportAsync(filter, cancellationToken);
        var pdf = await reports.ExportPdfAsync(data, cancellationToken);
        return File(pdf, "application/pdf", $"financial-report-{DateTimeOffset.UtcNow:yyyyMMdd}.pdf");
    }
}