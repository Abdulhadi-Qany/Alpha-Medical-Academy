using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Financial;

public sealed class RefundService(
    ApplicationDbContext dbContext,
    IOptions<FinancialOptions> financialOptions,
    IOptions<PaymentOptions> paymentOptions)
{
    private readonly PaymentOptions _payment = paymentOptions.Value;

    public async Task<Refund> RequestAsync(Guid invoiceId, Guid studentId, RefundRequestInput input, CancellationToken cancellationToken)
    {
        var invoice = await dbContext.Invoices
            .Include(i => i.Lines)
            .Include(i => i.Refunds)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new InvalidOperationException("Invoice not found.");

        if (invoice.StudentUserId != studentId)
            throw new InvalidOperationException("You can only request refunds for your own invoices.");

        if (invoice.Status == InvoiceStatus.Cancelled || invoice.Status == InvoiceStatus.Refunded)
            throw new InvalidOperationException("This invoice cannot be refunded.");

        var policy = await GetApplicablePolicyAsync(invoice, cancellationToken);
        if (!IsEligibleForRefund(invoice, policy))
            throw new InvalidOperationException("This invoice is not eligible for a refund per the refund policy.");

        if (!policy.AllowedReasons.Contains(input.Reason))
            throw new InvalidOperationException("The selected reason is not allowed for this invoice.");

        var existingPending = invoice.Refunds.Any(r => r.Status is RefundStatus.Requested or RefundStatus.UnderReview);
        if (existingPending)
            throw new InvalidOperationException("A refund request is already pending for this invoice.");

        var maxRefundable = invoice.TotalAmount - invoice.RefundedAmount;
        var refundAmount = input.Type == RefundType.Full ? maxRefundable : Math.Min(input.Amount ?? 0, maxRefundable);
        if (refundAmount <= 0)
            throw new InvalidOperationException("Refund amount must be greater than zero.");

        if (refundAmount > maxRefundable)
            throw new InvalidOperationException("Refund amount exceeds the refundable balance.");

        var refund = new Refund
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoiceId,
            RequestedByUserId = studentId,
            Status = policy.RequireApproval ? RefundStatus.UnderReview : RefundStatus.Approved,
            Type = input.Type,
            Reason = input.Reason,
            ReasonNotes = input.ReasonNotes?.Trim(),
            SupportingDocumentsJson = string.IsNullOrWhiteSpace(input.SupportingDocumentsJson) ? "[]" : input.SupportingDocumentsJson,
            Amount = refundAmount,
            Currency = invoice.Currency,
            RequestedAtUtc = DateTimeOffset.UtcNow,
            Lines = BuildRefundLines(invoice, refundAmount, input.Type, input.LineAmounts)
        };

        dbContext.Refunds.Add(refund);
        await dbContext.SaveChangesAsync(cancellationToken);
        return refund;
    }

    public async Task<Refund> ReviewAsync(Guid refundId, Guid reviewerId, RefundReviewInput input, CancellationToken cancellationToken)
    {
        var refund = await dbContext.Refunds
            .Include(r => r.Invoice)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == refundId, cancellationToken)
            ?? throw new InvalidOperationException("Refund not found.");

        if (refund.Status is not (RefundStatus.Requested or RefundStatus.UnderReview))
            throw new InvalidOperationException("This refund has already been reviewed.");

        refund.ReviewedByUserId = reviewerId;
        refund.ReviewedAtUtc = DateTimeOffset.UtcNow;
        refund.ReviewNotes = input.Notes?.Trim();

        if (!input.Approve)
        {
            refund.Status = RefundStatus.Rejected;
            await dbContext.SaveChangesAsync(cancellationToken);
            return refund;
        }

        refund.Status = RefundStatus.Approved;
        if (input.Amount.HasValue)
        {
            var maxRefundable = refund.Invoice.TotalAmount - refund.Invoice.RefundedAmount;
            if (input.Amount.Value > maxRefundable)
                throw new InvalidOperationException("Approved amount exceeds refundable balance.");
            refund.Amount = input.Amount.Value;
            refund.Lines = BuildRefundLines(refund.Invoice, refund.Amount, refund.Type, input.LineAmounts);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return refund;
    }

    public async Task<Refund> ProcessAsync(Guid refundId, string? paymentReference, CancellationToken cancellationToken)
    {
        var refund = await dbContext.Refunds
            .Include(r => r.Invoice)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == refundId, cancellationToken)
            ?? throw new InvalidOperationException("Refund not found.");

        if (refund.Status != RefundStatus.Approved)
            throw new InvalidOperationException("Refund must be approved before processing.");

        refund.Status = RefundStatus.Processed;
        refund.ProcessedAtUtc = DateTimeOffset.UtcNow;
        refund.PaymentReference = paymentReference;

        refund.Invoice.RefundedAmount += refund.Amount;
        refund.Invoice.Status = refund.Invoice.RefundedAmount >= refund.Invoice.TotalAmount
            ? InvoiceStatus.Refunded
            : InvoiceStatus.PartiallyRefunded;
        refund.Invoice.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return refund;
    }

    public async Task<List<Refund>> ListAsync(RefundListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.Refunds
            .Include(r => r.Invoice)
                .ThenInclude(i => i.Student)
            .Include(r => r.RequestedBy)
            .Include(r => r.ReviewedBy)
            .AsQueryable();

        if (filter.InvoiceId.HasValue) query = query.Where(r => r.InvoiceId == filter.InvoiceId.Value);
        if (filter.StudentId.HasValue) query = query.Where(r => r.RequestedByUserId == filter.StudentId.Value);
        if (filter.Status.HasValue) query = query.Where(r => r.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) query = query.Where(r => r.RequestedAtUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(r => r.RequestedAtUtc <= filter.ToDate.Value);
        if (filter.Type.HasValue) query = query.Where(r => r.Type == filter.Type.Value);

        return await query
            .OrderByDescending(r => r.RequestedAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(RefundListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.Refunds.AsQueryable();

        if (filter.InvoiceId.HasValue) query = query.Where(r => r.InvoiceId == filter.InvoiceId.Value);
        if (filter.StudentId.HasValue) query = query.Where(r => r.RequestedByUserId == filter.StudentId.Value);
        if (filter.Status.HasValue) query = query.Where(r => r.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) query = query.Where(r => r.RequestedAtUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(r => r.RequestedAtUtc <= filter.ToDate.Value);
        if (filter.Type.HasValue) query = query.Where(r => r.Type == filter.Type.Value);

        return await query.CountAsync(cancellationToken);
    }

    private async Task<RefundPolicy> GetApplicablePolicyAsync(Invoice invoice, CancellationToken cancellationToken)
    {
        var policy = await dbContext.RefundPolicies
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .FirstOrDefaultAsync(cancellationToken);

        return policy ?? new RefundPolicy
        {
            Id = Guid.NewGuid(),
            Name = "Default",
            EligibilityDays = 14,
            MaxProgressPercent = 20m,
            AllowPartialRefund = true,
            RequireApproval = true,
            AllowedReasons = Enum.GetValues<RefundReason>().ToList()
        };
    }

    private static bool IsEligibleForRefund(Invoice invoice, RefundPolicy policy)
    {
        var daysSinceInvoice = (DateTimeOffset.UtcNow - invoice.InvoiceDateUtc).TotalDays;
        if (daysSinceInvoice > policy.EligibilityDays) return false;

        if (invoice.Lines.Any(l => l.ItemType == OrderItemType.Course && l.CourseId.HasValue))
        {
            var courseId = invoice.Lines.First(l => l.ItemType == OrderItemType.Course && l.CourseId.HasValue).CourseId!.Value;
            var enrollment = invoice.Lines.FirstOrDefault(l => l.CourseId == courseId);
            // Progress check would require LessonProgress data; simplified for now
        }
        return true;
    }

    private static List<RefundLine> BuildRefundLines(Invoice invoice, decimal refundAmount, RefundType type, Dictionary<Guid, decimal>? lineAmounts)
    {
        var lines = new List<RefundLine>();
        var remaining = refundAmount;

        if (type == RefundType.Full)
        {
            foreach (var invoiceLine in invoice.Lines)
            {
                var amount = invoiceLine.LineTotal - (invoiceLine.LineTotal * invoice.RefundedAmount / invoice.TotalAmount);
                if (amount > 0)
                {
                    lines.Add(new RefundLine
                    {
                        Id = Guid.NewGuid(),
                        InvoiceLineId = invoiceLine.Id,
                        Amount = Math.Round(amount, 2)
                    });
                    remaining -= amount;
                }
            }
        }
        else if (lineAmounts != null)
        {
            foreach (var kvp in lineAmounts)
            {
                var invoiceLine = invoice.Lines.FirstOrDefault(l => l.Id == kvp.Key);
                if (invoiceLine != null && kvp.Value > 0)
                {
                    lines.Add(new RefundLine
                    {
                        Id = Guid.NewGuid(),
                        InvoiceLineId = invoiceLine.Id,
                        Amount = Math.Round(Math.Min(kvp.Value, invoiceLine.LineTotal), 2)
                    });
                }
            }
        }
        else
        {
            // Proportional distribution
            var total = invoice.Lines.Sum(l => l.LineTotal);
            foreach (var invoiceLine in invoice.Lines)
            {
                var amount = Math.Round(refundAmount * invoiceLine.LineTotal / total, 2);
                if (amount > 0)
                {
                    lines.Add(new RefundLine
                    {
                        Id = Guid.NewGuid(),
                        InvoiceLineId = invoiceLine.Id,
                        Amount = amount
                    });
                }
            }
        }

        return lines;
    }
}

public sealed record RefundRequestInput(
    RefundType Type,
    RefundReason Reason,
    string? ReasonNotes,
    string? SupportingDocumentsJson,
    decimal? Amount,
    Dictionary<Guid, decimal>? LineAmounts);

public sealed record RefundReviewInput(
    bool Approve,
    string? Notes,
    decimal? Amount,
    Dictionary<Guid, decimal>? LineAmounts);

public sealed record RefundListFilter(
    Guid? InvoiceId = null,
    Guid? StudentId = null,
    RefundStatus? Status = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    RefundType? Type = null,
    int Page = 1,
    int PageSize = 20);