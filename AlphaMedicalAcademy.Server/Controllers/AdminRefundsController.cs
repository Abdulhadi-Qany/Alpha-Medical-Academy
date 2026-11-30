using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Financial;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/financial/refunds")]
[Authorize(Policy = "finance.view")]
public sealed class AdminRefundsController(RefundService refunds) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? invoiceId,
        [FromQuery] Guid? studentId,
        [FromQuery] RefundStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] RefundType? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var filter = new RefundListFilter(invoiceId, studentId, status, fromDate, toDate, type, page, pageSize);
        var items = await refunds.ListAsync(filter, cancellationToken);
        var total = await refunds.CountAsync(filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var refund = await refunds.ListAsync(new RefundListFilter(), cancellationToken);
        var item = refund.FirstOrDefault(r => r.Id == id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = "finance.manage")]
    public async Task<IActionResult> Review(Guid id, [FromBody] RefundReviewInput input, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out var reviewerId))
            return Unauthorized();

        try
        {
            var refund = await refunds.ReviewAsync(id, reviewerId, input, cancellationToken);
            return Ok(refund);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/process")]
    [Authorize(Policy = "finance.manage")]
    public async Task<IActionResult> Process(Guid id, [FromBody] ProcessRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var refund = await refunds.ProcessAsync(id, request.PaymentReference, cancellationToken);
            return Ok(refund);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    public sealed record ProcessRequest(string? PaymentReference);
}