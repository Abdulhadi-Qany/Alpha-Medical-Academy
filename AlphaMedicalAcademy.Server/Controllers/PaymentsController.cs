using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/payments")]
[Authorize]
public sealed class PaymentsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("my")]
    public async Task<IActionResult> MyPayments(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var transactions = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.Order.StudentUserId == studentId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(t => new
            {
                t.Id,
                t.TransactionNumber,
                t.OrderId,
                orderNumber = t.Order.OrderNumber,
                t.Provider,
                t.ProviderReference,
                t.Amount,
                t.Currency,
                status = t.Status.ToString(),
                t.FailureReason,
                t.RefundedAmount,
                refundStatus = t.RefundStatus.ToString(),
                t.CreatedAtUtc,
                t.SucceededAtUtc
            })
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(transactions);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTransaction(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var transaction = await dbContext.PaymentTransactions.AsNoTracking()
            .Include(t => t.Order).ThenInclude(o => o.Items)
            .Include(t => t.Refunds)
            .FirstOrDefaultAsync(t => t.Id == id && t.Order.StudentUserId == studentId, cancellationToken);
        if (transaction is null) return NotFound();

        Response.Headers.CacheControl = "no-store";
        return Ok(new
        {
            transaction.Id,
            transaction.TransactionNumber,
            transaction.OrderId,
            orderNumber = transaction.Order.OrderNumber,
            transaction.Provider,
            transaction.ProviderReference,
            transaction.Amount,
            transaction.Currency,
            status = transaction.Status.ToString(),
            transaction.FailureReason,
            transaction.RefundedAmount,
            refundStatus = transaction.RefundStatus.ToString(),
            transaction.CreatedAtUtc,
            transaction.SucceededAtUtc,
            items = transaction.Order.Items.Select(i => new { i.Description, i.Quantity, i.LineTotal }),
            refunds = transaction.Refunds.Select(r => new { r.Amount, r.Currency, r.Reason, r.Status, r.CreatedAtUtc })
        });
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}