using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/payments")]
[Authorize(Policy = "payments.view")]
public sealed class AdminPaymentsController(
    ApplicationDbContext dbContext,
    PaymentProcessingService processingService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] PaymentStatus? status,
        [FromQuery] string? provider,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.PaymentTransactions.AsNoTracking()
            .Include(t => t.Order).ThenInclude(o => o.Student)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.TransactionNumber.Contains(term) || t.Order.OrderNumber.Contains(term)
                || t.ProviderReference != null && t.ProviderReference.Contains(term)
                || t.Order.Student.Email.Contains(term));
        }
        if (status is PaymentStatus s) query = query.Where(t => t.Status == s);
        if (!string.IsNullOrWhiteSpace(provider)) query = query.Where(t => t.Provider == provider);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new
            {
                t.Id,
                t.TransactionNumber,
                t.OrderId,
                orderNumber = t.Order.OrderNumber,
                studentId = t.Order.StudentUserId,
                studentName = (t.Order.Student.FirstName + " " + t.Order.Student.LastName).Trim(),
                studentEmail = t.Order.Student.Email,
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
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var transaction = await dbContext.PaymentTransactions.AsNoTracking()
            .Include(t => t.Order).ThenInclude(o => o.Items)
            .Include(t => t.Refunds)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (transaction is null) return NotFound();

        Response.Headers.CacheControl = "no-store";
        return Ok(new
        {
            transaction.Id,
            transaction.TransactionNumber,
            transaction.OrderId,
            orderNumber = transaction.Order.OrderNumber,
            studentName = (transaction.Order.Student.FirstName + " " + transaction.Order.Student.LastName).Trim(),
            studentEmail = transaction.Order.Student.Email,
            transaction.Provider,
            transaction.ProviderReference,
            transaction.Amount,
            transaction.Currency,
            status = transaction.Status.ToString(),
            transaction.FailureReason,
            transaction.RefundedAmount,
            refundStatus = transaction.RefundStatus.ToString(),
            transaction.IdempotencyKey,
            transaction.CreatedAtUtc,
            transaction.SucceededAtUtc,
            items = transaction.Order.Items.Select(i => new { i.Description, i.Quantity, i.UnitPrice, i.LineTotal }),
            refunds = transaction.Refunds.Select(r => new { r.Amount, r.Currency, r.Reason, status = r.Status.ToString(), r.CreatedAtUtc })
        });
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = "payments.manage")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await processingService.ConfirmManualAsync(id, TryGetUserId() ?? Guid.Empty, cancellationToken);
            return Ok(new { transaction.Id, status = transaction.Status.ToString() });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = ex.Message });
        }
    }

    [HttpPost("{id:guid}/refund")]
    [Authorize(Policy = "payments.manage")]
    public async Task<IActionResult> Refund(Guid id, [FromBody] RefundRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var refund = await processingService.RefundAsync(id, request.Amount, request.Reason, TryGetUserId() ?? Guid.Empty, cancellationToken);
            return Ok(new { refund.Id, refund.Amount, refund.Currency, status = refund.Status.ToString() });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = ex.Message });
        }
    }

    [HttpGet("reconcile")]
    public async Task<IActionResult> Reconcile(CancellationToken cancellationToken)
    {
        var grouped = await dbContext.PaymentTransactions.AsNoTracking()
            .GroupBy(t => t.Status)
            .Select(g => new { status = g.Key.ToString(), count = g.Count(), amount = g.Sum(t => t.Amount) })
            .ToListAsync(cancellationToken);
        var totalAmount = await dbContext.PaymentTransactions.AsNoTracking().SumAsync(t => t.Amount, cancellationToken);
        var refundedAmount = await dbContext.PaymentTransactions.AsNoTracking().SumAsync(t => t.RefundedAmount, cancellationToken);
        var pendingWebhooks = await dbContext.PaymentWebhookEvents.AsNoTracking().CountAsync(e => e.ProcessedAtUtc == null, cancellationToken);
        return Ok(new { byStatus = grouped, totalAmount, refundedAmount, pendingWebhooks });
    }

    [HttpGet("export")]
    [Authorize(Policy = "payments.export")]
    public async Task<IActionResult> Export([FromQuery] PaymentStatus? status, CancellationToken cancellationToken)
    {
        var query = dbContext.PaymentTransactions.AsNoTracking().Include(t => t.Order).AsQueryable();
        if (status is PaymentStatus s) query = query.Where(t => t.Status == s);

        var rows = await query.OrderByDescending(t => t.CreatedAtUtc)
            .Select(t => new
            {
                t.TransactionNumber,
                OrderNumber = t.Order.OrderNumber,
                StudentEmail = t.Order.Student.Email,
                t.Provider,
                t.ProviderReference,
                t.Amount,
                t.Currency,
                Status = t.Status.ToString(),
                t.RefundedAmount,
                t.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("TransactionNumber,OrderNumber,StudentEmail,Provider,ProviderReference,Amount,Currency,Status,RefundedAmount,CreatedAtUtc");
        foreach (var row in rows)
            csv.AppendLine(string.Join(",",
                Csv(row.TransactionNumber), Csv(row.OrderNumber), Csv(row.StudentEmail), Csv(row.Provider),
                Csv(row.ProviderReference ?? string.Empty), row.Amount, row.Currency, row.Status, row.RefundedAmount,
                row.CreatedAtUtc.ToString("o")));
        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", $"payments-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private Guid? TryGetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    public sealed record RefundRequest(decimal? Amount, string? Reason);
}