using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Financial;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/financial/invoices")]
[Authorize(Policy = "finance.view")]
public sealed class AdminInvoicesController(InvoiceService invoices) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? studentId,
        [FromQuery] Guid? organizationId,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var filter = new InvoiceListFilter(studentId, organizationId, status, fromDate, toDate, search, page, pageSize);
        var items = await invoices.ListAsync(filter, cancellationToken);
        var total = await invoices.CountAsync(filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await invoices.GetByIdAsync(id, cancellationToken);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [HttpGet("number/{number}")]
    public async Task<IActionResult> GetByNumber(string number, CancellationToken cancellationToken)
    {
        var invoice = await invoices.GetByNumberAsync(number, cancellationToken);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [HttpPost("{id:guid}/status")]
    [Authorize(Policy = "finance.manage")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest request, CancellationToken cancellationToken)
    {
        await invoices.UpdateStatusAsync(id, request.Status, cancellationToken);
        return Ok(new { id, status = request.Status.ToString() });
    }

    [HttpGet("{id:guid}/receipt")]
    [Authorize(Policy = "finance.view")]
    public async Task<IActionResult> GetReceipt(Guid id, [FromServices] ReceiptService receipts, CancellationToken cancellationToken)
    {
        try
        {
            var pdf = await receipts.GenerateReceiptPdfAsync(id, cancellationToken);
            return File(pdf, "application/pdf", $"receipt-{id}.pdf");
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }

    public sealed record UpdateStatusRequest(InvoiceStatus Status);
}