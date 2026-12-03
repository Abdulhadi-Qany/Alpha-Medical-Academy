using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Financial;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/student/refunds")]
[Authorize]
public sealed class StudentRefundsController(RefundService refunds) : ControllerBase
{
    [HttpPost("request")]
    public async Task<IActionResult> RequestRefund([FromBody] StudentRefundRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var studentId))
            return Unauthorized();

        try
        {
            var refund = await refunds.RequestAsync(request.InvoiceId, studentId, new RefundRequestInput(
                request.Type,
                request.Reason,
                request.ReasonNotes,
                request.SupportingDocumentsJson,
                request.Amount,
                request.LineAmounts), cancellationToken);

            return Ok(new
            {
                refund.Id,
                refund.InvoiceId,
                refund.Amount,
                refund.Currency,
                refund.Status,
                refund.RequestedAtUtc
            });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] RefundStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var studentId))
            return Unauthorized();

        var filter = new RefundListFilter(null, studentId, status, fromDate, toDate, null, page, pageSize);
        var items = await refunds.ListAsync(filter, cancellationToken);
        var total = await refunds.CountAsync(filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var studentId))
            return Unauthorized();

        var filter = new RefundListFilter(null, studentId, null, null, null, null, 1, 1);
        var refundsList = await refunds.ListAsync(filter, cancellationToken);
        var refund = refundsList.FirstOrDefault(r => r.Id == id);
        return refund is null ? NotFound() : Ok(refund);
    }

    public sealed record StudentRefundRequest(
        Guid InvoiceId,
        RefundType Type,
        RefundReason Reason,
        string? ReasonNotes,
        string? SupportingDocumentsJson,
        decimal? Amount,
        Dictionary<Guid, decimal>? LineAmounts);
}