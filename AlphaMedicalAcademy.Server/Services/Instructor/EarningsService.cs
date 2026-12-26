using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class EarningsService(ApplicationDbContext dbContext)
{
    public async Task<InstructorEarnings> RecordEarningAsync(InstructorEarningInput input, CancellationToken cancellationToken)
    {
        var instructorProfile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.Id == input.InstructorProfileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");

        var paymentOrder = await dbContext.PaymentOrders
            .FirstOrDefaultAsync(o => o.Id == input.PaymentOrderId, cancellationToken)
            ?? throw new InvalidOperationException("Payment order not found.");

        if (paymentOrder.Status != OrderStatus.Completed)
            throw new InvalidOperationException("Payment order must be completed to record earnings.");

        var existing = await dbContext.InstructorEarnings
            .FirstOrDefaultAsync(e => e.PaymentOrderId == input.PaymentOrderId && e.InstructorProfileId == input.InstructorProfileId, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException("Earnings already recorded for this payment order.");

        var (instructorShare, platformFee) = CalculateShares(instructorProfile, paymentOrder.TotalAmount);

        var earning = new InstructorEarnings
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = input.InstructorProfileId,
            CourseId = input.CourseId,
            PaymentOrderId = input.PaymentOrderId,
            GrossAmount = paymentOrder.TotalAmount,
            InstructorShare = instructorShare,
            PlatformFee = platformFee,
            Currency = paymentOrder.Currency,
            EarnedAtUtc = paymentOrder.PaidAtUtc ?? DateTimeOffset.UtcNow,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.InstructorEarnings.Add(earning);
        dbContext.InstructorFinancialLedgerEntries.Add(new InstructorFinancialLedgerEntry
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = input.InstructorProfileId,
            CourseId = input.CourseId,
            PaymentOrderId = input.PaymentOrderId,
            EntryType = FinancialLedgerEntryType.Sale,
            Amount = instructorShare,
            Currency = earning.Currency,
            Reference = paymentOrder.OrderNumber,
            Description = "Instructor share recorded from completed payment",
            RecordedAtUtc = earning.EarnedAtUtc
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return earning;
    }

    public async Task<List<InstructorEarnings>> GetEarningsAsync(Guid instructorProfileId, EarningsFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorEarnings
            .Include(e => e.Course)
            .Include(e => e.PaymentOrder)
            .Include(e => e.Payout)
            .Where(e => e.InstructorProfileId == instructorProfileId);

        if (filter.CourseId.HasValue) query = query.Where(e => e.CourseId == filter.CourseId.Value);
        if (filter.FromDate.HasValue) query = query.Where(e => e.EarnedAtUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(e => e.EarnedAtUtc <= filter.ToDate.Value);
        if (filter.HasPayout.HasValue)
            query = filter.HasPayout.Value ? query.Where(e => e.PayoutId != null) : query.Where(e => e.PayoutId == null);

        return await query
            .OrderByDescending(e => e.EarnedAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountEarningsAsync(Guid instructorProfileId, EarningsFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorEarnings
            .Where(e => e.InstructorProfileId == instructorProfileId);

        if (filter.CourseId.HasValue) query = query.Where(e => e.CourseId == filter.CourseId.Value);
        if (filter.FromDate.HasValue) query = query.Where(e => e.EarnedAtUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(e => e.EarnedAtUtc <= filter.ToDate.Value);
        if (filter.HasPayout.HasValue)
            query = filter.HasPayout.Value ? query.Where(e => e.PayoutId != null) : query.Where(e => e.PayoutId == null);

        return await query.CountAsync(cancellationToken);
    }

    public async Task<EarningsSummary> GetSummaryAsync(Guid instructorProfileId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var fromDate = from ?? DateTimeOffset.UtcNow.AddMonths(-1);
        var toDate = to ?? DateTimeOffset.UtcNow;

        var query = dbContext.InstructorEarnings
            .Where(e => e.InstructorProfileId == instructorProfileId && e.EarnedAtUtc >= fromDate && e.EarnedAtUtc <= toDate);

        var earnings = await query.ToListAsync(cancellationToken);

        var totalEarnings = earnings.Sum(e => e.InstructorShare);
        var pendingEarnings = earnings.Where(e => e.PayoutId == null).Sum(e => e.InstructorShare);
        var paidEarnings = await dbContext.InstructorEarnings
            .Where(e => e.InstructorProfileId == instructorProfileId
                && e.PayoutId != null
                && e.Payout.Status == PayoutStatus.Completed
                && e.EarnedAtUtc >= fromDate && e.EarnedAtUtc <= toDate)
            .SumAsync(e => (decimal?)e.InstructorShare, cancellationToken) ?? 0m;

        var earningsByCourse = earnings
            .GroupBy(e => e.CourseId)
            .Select(g => new CourseEarningsSummary(
                g.Key,
                g.First().Course?.Title ?? "Unknown",
                g.Sum(e => e.GrossAmount),
                g.Sum(e => e.InstructorShare),
                g.Sum(e => e.PlatformFee),
                g.Count()
            ))
            .OrderByDescending(c => c.InstructorShare)
            .ToList();

        var earningsByDay = earnings
            .GroupBy(e => e.EarnedAtUtc.Date)
            .Select(g => new DailyEarnings(g.Key, g.Sum(e => e.InstructorShare)))
            .OrderBy(d => d.Date)
            .ToList();

        return new EarningsSummary(
            instructorProfileId,
            fromDate,
            toDate,
            totalEarnings,
            pendingEarnings,
            paidEarnings,
            earningsByCourse,
            earningsByDay
        );
    }

    public async Task<InstructorPayout> RequestPayoutAsync(Guid instructorProfileId, PayoutRequestInput input, CancellationToken cancellationToken)
    {
        var instructorProfile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.Id == instructorProfileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");

        var pendingEarnings = await dbContext.InstructorEarnings
            .Where(e => e.InstructorProfileId == instructorProfileId && e.PayoutId == null)
            .ToListAsync(cancellationToken);

        if (!pendingEarnings.Any())
            throw new InvalidOperationException("No pending earnings to payout.");

        var earningsToPayout = pendingEarnings;
        if (input.EarningIds is not null && input.EarningIds.Any())
        {
            earningsToPayout = pendingEarnings.Where(e => input.EarningIds.Contains(e.Id)).ToList();
            if (earningsToPayout.Count != input.EarningIds.Count)
                throw new InvalidOperationException("Some specified earnings were not found or already paid out.");
        }

        var totalAmount = earningsToPayout.Sum(e => e.InstructorShare);
        if (totalAmount <= 0)
            throw new InvalidOperationException("Payout amount must be greater than zero.");

        var payout = new InstructorPayout
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = instructorProfileId,
            Amount = totalAmount,
            NetAmount = totalAmount,
            Currency = earningsToPayout.First().Currency,
            Status = PayoutStatus.Submitted,
            Notes = input.Notes?.Trim(),
            RequestedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var earning in earningsToPayout)
        {
            earning.PayoutId = payout.Id;
        }

        dbContext.InstructorPayouts.Add(payout);
        dbContext.InstructorFinancialLedgerEntries.Add(new InstructorFinancialLedgerEntry
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = instructorProfileId,
            PayoutId = payout.Id,
            EntryType = FinancialLedgerEntryType.PayoutReservation,
            Amount = -totalAmount,
            Currency = payout.Currency,
            Reference = payout.Id.ToString(),
            Description = "Funds reserved for payout request",
            RecordedAtUtc = payout.RequestedAtUtc
        });
        dbContext.InstructorFinancialAuditEvents.Add(new InstructorFinancialAuditEvent
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = instructorProfileId,
            EventType = "PayoutRequested",
            ReferenceId = payout.Id,
            Description = "Payout request submitted and funds reserved.",
            OccurredAtUtc = payout.RequestedAtUtc
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return payout;
    }

    public async Task<InstructorPayout> ProcessPayoutAsync(Guid payoutId, Guid adminUserId, PayoutProcessInput input, CancellationToken cancellationToken)
    {
        var payout = await dbContext.InstructorPayouts
            .Include(p => p.InstructorProfile)
            .Include(p => p.Earnings)
            .FirstOrDefaultAsync(p => p.Id == payoutId, cancellationToken)
            ?? throw new InvalidOperationException("Payout not found.");

        if (payout.Status is not (PayoutStatus.Pending or PayoutStatus.Submitted))
            throw new InvalidOperationException("Payout has already been processed.");

        payout.Status = input.Approve ? PayoutStatus.Approved : PayoutStatus.Rejected;
        payout.Notes = input.Notes?.Trim();
        payout.ProcessedAtUtc = DateTimeOffset.UtcNow;

        if (input.Approve)
        {
            payout.PaymentReference = input.PaymentReference?.Trim();
            payout.ApprovedAtUtc = DateTimeOffset.UtcNow;
            payout.Status = PayoutStatus.Processing;
        }
        else
        {
            payout.RejectedAtUtc = DateTimeOffset.UtcNow;
            foreach (var earning in payout.Earnings) earning.PayoutId = null;
            dbContext.InstructorFinancialLedgerEntries.Add(new InstructorFinancialLedgerEntry
            {
                Id = Guid.NewGuid(),
                InstructorProfileId = payout.InstructorProfileId,
                PayoutId = payout.Id,
                EntryType = FinancialLedgerEntryType.PayoutReleased,
                Amount = payout.Amount,
                Currency = payout.Currency,
                Reference = payout.Id.ToString(),
                Description = "Reserved payout funds released after rejection",
                RecordedAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return payout;
    }

    public async Task<InstructorPayout?> CancelPayoutAsync(Guid instructorProfileId, Guid payoutId, CancellationToken cancellationToken)
    {
        var payout = await dbContext.InstructorPayouts
            .Include(p => p.Earnings)
            .SingleOrDefaultAsync(p => p.Id == payoutId && p.InstructorProfileId == instructorProfileId, cancellationToken);
        if (payout is null) return null;
        if (payout.Status is not (PayoutStatus.Draft or PayoutStatus.Submitted or PayoutStatus.Pending or PayoutStatus.PendingReview or PayoutStatus.Approved))
            throw new InvalidOperationException("This payout can no longer be canceled.");

        payout.Status = PayoutStatus.Cancelled;
        payout.CanceledAtUtc = DateTimeOffset.UtcNow;
        foreach (var earning in payout.Earnings) earning.PayoutId = null;
        dbContext.InstructorFinancialLedgerEntries.Add(new InstructorFinancialLedgerEntry
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = instructorProfileId,
            PayoutId = payout.Id,
            EntryType = FinancialLedgerEntryType.PayoutReleased,
            Amount = payout.Amount,
            Currency = payout.Currency,
            Reference = payout.Id.ToString(),
            Description = "Reserved payout funds released after cancellation",
            RecordedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return payout;
    }

    public async Task<InstructorPayout?> CompletePayoutAsync(Guid payoutId, Guid adminUserId, string? providerReference,
        CancellationToken cancellationToken)
    {
        var payout = await dbContext.InstructorPayouts
            .Include(p => p.Earnings)
            .SingleOrDefaultAsync(p => p.Id == payoutId, cancellationToken);
        if (payout is null) return null;
        if (payout.Status != PayoutStatus.Processing)
            throw new InvalidOperationException("Only processing payouts can be completed.");

        payout.Status = PayoutStatus.Completed;
        payout.CompletedAtUtc = DateTimeOffset.UtcNow;
        payout.ProcessedAtUtc ??= DateTimeOffset.UtcNow;
        payout.ProviderReference = providerReference?.Trim();
        dbContext.InstructorFinancialLedgerEntries.Add(new InstructorFinancialLedgerEntry
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = payout.InstructorProfileId,
            PayoutId = payout.Id,
            EntryType = FinancialLedgerEntryType.PayoutCompleted,
            Amount = payout.NetAmount,
            Currency = payout.Currency,
            Reference = providerReference ?? payout.Id.ToString(),
            Description = "Verified payout completed",
            RecordedAtUtc = DateTimeOffset.UtcNow
        });
        dbContext.InstructorFinancialAuditEvents.Add(new InstructorFinancialAuditEvent
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = payout.InstructorProfileId,
            EventType = "PayoutCompleted",
            ReferenceId = payout.Id,
            Description = "Verified payout completion recorded.",
            OccurredAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return payout;
    }

    public async Task<List<InstructorPayout>> GetPayoutsAsync(Guid instructorProfileId, PayoutFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorPayouts
            .Include(p => p.InstructorProfile)
            .Include(p => p.Earnings)
            .Where(p => p.InstructorProfileId == instructorProfileId);

        if (filter.Status.HasValue) query = query.Where(p => p.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) query = query.Where(p => p.RequestedAtUtc >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(p => p.RequestedAtUtc <= filter.ToDate.Value);

        return await query
            .OrderByDescending(p => p.RequestedAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
    }

    private (decimal instructorShare, decimal platformFee) CalculateShares(InstructorProfile profile, decimal grossAmount)
    {
        decimal instructorShare;
        if (profile.RevenueShareType == RevenueShareType.Percentage)
        {
            instructorShare = Math.Round(grossAmount * profile.RevenueShareValue / 100m, 2);
        }
        else
        {
            instructorShare = Math.Min(profile.RevenueShareValue, grossAmount);
        }
        var platformFee = Math.Round(grossAmount - instructorShare, 2);
        return (instructorShare, platformFee);
    }
}

public sealed record InstructorEarningInput(
    Guid InstructorProfileId,
    Guid CourseId,
    Guid PaymentOrderId);

public sealed record EarningsFilter
{
    public Guid? CourseId { get; init; }
    public DateTimeOffset? FromDate { get; init; }
    public DateTimeOffset? ToDate { get; init; }
    public bool? HasPayout { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;

    public EarningsFilter(Guid? courseId = null, DateTimeOffset? fromDate = null, DateTimeOffset? toDate = null, bool? hasPayout = null, int page = 1, int pageSize = 20)
    {
        CourseId = courseId;
        FromDate = fromDate;
        ToDate = toDate;
        HasPayout = hasPayout;
        Page = page;
        PageSize = pageSize;
    }
}

public sealed class EarningsSummary
{
    public Guid InstructorProfileId { get; init; }
    public DateTimeOffset FromDate { get; init; }
    public DateTimeOffset ToDate { get; init; }
    public decimal TotalEarnings { get; init; }
    public decimal PendingEarnings { get; init; }
    public decimal PaidEarnings { get; init; }
    public List<CourseEarningsSummary> EarningsByCourse { get; init; } = new();
    public List<DailyEarnings> EarningsByDay { get; init; } = new();

    public EarningsSummary(
        Guid instructorProfileId,
        DateTimeOffset fromDate,
        DateTimeOffset toDate,
        decimal totalEarnings,
        decimal pendingEarnings,
        decimal paidEarnings,
        List<CourseEarningsSummary> earningsByCourse,
        List<DailyEarnings> earningsByDay)
    {
        InstructorProfileId = instructorProfileId;
        FromDate = fromDate;
        ToDate = toDate;
        TotalEarnings = totalEarnings;
        PendingEarnings = pendingEarnings;
        PaidEarnings = paidEarnings;
        EarningsByCourse = earningsByCourse;
        EarningsByDay = earningsByDay;
    }
}

public sealed class CourseEarningsSummary
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public decimal GrossAmount { get; init; }
    public decimal InstructorShare { get; init; }
    public decimal PlatformFee { get; init; }
    public int OrderCount { get; init; }

    public CourseEarningsSummary(Guid courseId, string courseTitle, decimal grossAmount, decimal instructorShare, decimal platformFee, int orderCount)
    {
        CourseId = courseId;
        CourseTitle = courseTitle;
        GrossAmount = grossAmount;
        InstructorShare = instructorShare;
        PlatformFee = platformFee;
        OrderCount = orderCount;
    }
}

public sealed class DailyEarnings
{
    public DateTime Date { get; init; }
    public decimal Earnings { get; init; }

    public DailyEarnings(DateTime date, decimal earnings)
    {
        Date = date;
        Earnings = earnings;
    }
}

public sealed class PayoutRequestInput
{
    public List<Guid>? EarningIds { get; init; }
    public string? Notes { get; init; }
}

public sealed class PayoutProcessInput
{
    public bool Approve { get; init; }
    public string? Notes { get; init; }
    public string? PaymentReference { get; init; }
}

public sealed class PayoutFilter
{
    public PayoutStatus? Status { get; init; }
    public DateTimeOffset? FromDate { get; init; }
    public DateTimeOffset? ToDate { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;

    public PayoutFilter(PayoutStatus? status = null, DateTimeOffset? fromDate = null, DateTimeOffset? toDate = null, int page = 1, int pageSize = 20)
    {
        Status = status;
        FromDate = fromDate;
        ToDate = toDate;
        Page = page;
        PageSize = pageSize;
    }
}