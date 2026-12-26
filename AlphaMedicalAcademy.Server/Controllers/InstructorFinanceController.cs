using System.Globalization;
using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/finance")]
[Authorize(Policy = "earnings.view")]
public sealed class InstructorFinanceController(
    ApplicationDbContext dbContext,
    InstructorProfileService profiles,
    EarningsService earnings) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var summary = await earnings.GetSummaryAsync(profile.Id, from, to, cancellationToken);
        var reserved = await dbContext.InstructorPayouts.AsNoTracking()
            .Where(p => p.InstructorProfileId == profile.Id
                && (p.Status == PayoutStatus.Submitted
                    || p.Status == PayoutStatus.Pending
                    || p.Status == PayoutStatus.PendingReview
                    || p.Status == PayoutStatus.Approved
                    || p.Status == PayoutStatus.Processing))
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
        var paid = await dbContext.InstructorPayouts.AsNoTracking()
            .Where(p => p.InstructorProfileId == profile.Id && p.Status == PayoutStatus.Completed)
            .SumAsync(p => (decimal?)p.NetAmount, cancellationToken) ?? 0m;
        var refunds = await dbContext.InstructorEarnings.AsNoTracking()
            .Where(e => e.InstructorProfileId == profile.Id)
            .SumAsync(e => (decimal?)e.PaymentOrder.DiscountAmount, cancellationToken) ?? 0m;
        return Ok(new
        {
            lifetimeGrossSales = summary.EarningsByCourse.Sum(c => c.GrossAmount),
            totalDiscounts = refunds,
            totalRefunds = await GetRefundTotalAsync(profile.Id, cancellationToken),
            platformCommission = summary.EarningsByCourse.Sum(c => c.PlatformFee),
            netInstructorEarnings = summary.TotalEarnings,
            availableBalance = Math.Max(0m, summary.PendingEarnings - reserved),
            pendingBalance = reserved,
            processingBalance = await dbContext.InstructorPayouts.AsNoTracking()
                .Where(p => p.InstructorProfileId == profile.Id && p.Status == PayoutStatus.Processing)
                .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m,
            paidBalance = paid,
            heldBalance = 0m
        });
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions([FromQuery] Guid? courseId,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var query = dbContext.InstructorEarnings.AsNoTracking()
            .Include(e => e.PaymentOrder).Include(e => e.Course)
            .Where(e => e.InstructorProfileId == profile.Id);
        if (courseId.HasValue) query = query.Where(e => e.CourseId == courseId.Value);
        if (from.HasValue) query = query.Where(e => e.EarnedAtUtc >= from.Value);
        if (to.HasValue) query = query.Where(e => e.EarnedAtUtc <= to.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(e => e.EarnedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new InstructorFinanceTransaction(
                e.PaymentOrderId, e.PaymentOrder != null ? e.PaymentOrder.OrderNumber : e.PaymentOrderId.ToString(),
                e.EarnedAtUtc, e.CourseId, e.Course != null ? e.Course.Title : "Unknown",
                e.PaymentOrder != null ? e.PaymentOrder.Status.ToString() : "Completed",
                e.GrossAmount, e.PaymentOrder != null ? e.PaymentOrder.DiscountAmount : 0m,
                0m, e.PlatformFee, e.InstructorShare, e.Currency))
            .ToListAsync(cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("transactions/{transactionId:guid}")]
    public async Task<IActionResult> TransactionDetail(Guid transactionId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var earning = await dbContext.InstructorEarnings.AsNoTracking()
            .Include(e => e.Course).Include(e => e.PaymentOrder)
            .SingleOrDefaultAsync(e => e.PaymentOrderId == transactionId && e.InstructorProfileId == profile.Id,
                cancellationToken);
        if (earning is null) return NotFound();
        var order = earning.PaymentOrder!;
        return Ok(new
        {
            transactionId,
            reference = order.OrderNumber,
            courseId = earning.CourseId,
            courseTitle = earning.Course?.Title,
            studentReference = order.StudentUserId,
            provider = order.ProviderName,
            paymentMethod = order.PaymentMethod.ToString(),
            currency = earning.Currency,
            status = order.Status.ToString(),
            grossAmount = earning.GrossAmount,
            discountAmount = order.DiscountAmount,
            amountPaid = order.TotalAmount,
            platformCommission = earning.PlatformFee,
            instructorEarnings = earning.InstructorShare,
            taxAmount = order.TaxAmount,
            timeline = new object[]
            {
                new { eventType = "PaymentCreated", occurredAtUtc = (DateTimeOffset?)order.CreatedAtUtc, status = "Recorded" },
                new { eventType = "PaymentConfirmed", occurredAtUtc = order.PaidAtUtc, status = order.Status.ToString() }
            }
        });
    }

    [HttpGet("courses")]
    public async Task<IActionResult> Courses(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var items = await dbContext.InstructorEarnings.AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.InstructorProfileId == profile.Id)
            .GroupBy(e => new { e.CourseId, CourseTitle = e.Course != null ? e.Course.Title : "Unknown" })
            .Select(g => new
            {
                courseId = g.Key.CourseId,
                courseTitle = g.Key.CourseTitle,
                paidEnrollments = g.Count(),
                grossSales = g.Sum(e => e.GrossAmount),
                platformCommission = g.Sum(e => e.PlatformFee),
                netInstructorEarnings = g.Sum(e => e.InstructorShare)
            })
            .OrderByDescending(x => x.netInstructorEarnings)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("earnings")]
    public async Task<IActionResult> Earnings([FromQuery] Guid? courseId,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var filter = new EarningsFilter(courseId, from, to, null, page, pageSize);
        var items = await earnings.GetEarningsAsync(profile.Id, filter, cancellationToken);
        var total = await earnings.CountEarningsAsync(profile.Id, filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("earnings/by-course")]
    public async Task<IActionResult> EarningsByCourse([FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var summary = await earnings.GetSummaryAsync(profile.Id, from, to, cancellationToken);
        return Ok(summary.EarningsByCourse);
    }

    [HttpGet("earnings/course/{courseId:guid}")]
    public async Task<IActionResult> CourseEarnings(Guid courseId,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var authorized = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .AnyAsync(a => a.InstructorProfileId == profile.Id && a.CourseId == courseId
                && a.CanViewAnalytics, cancellationToken);
        if (!authorized) return Forbid();
        var query = dbContext.InstructorEarnings.AsNoTracking()
            .Include(e => e.PaymentOrder).Include(e => e.Course)
            .Where(e => e.InstructorProfileId == profile.Id && e.CourseId == courseId);
        if (from.HasValue) query = query.Where(e => e.EarnedAtUtc >= from.Value);
        if (to.HasValue) query = query.Where(e => e.EarnedAtUtc <= to.Value);
        var records = await query.OrderByDescending(e => e.EarnedAtUtc).ToListAsync(cancellationToken);
        var byDay = records.GroupBy(e => e.EarnedAtUtc.Date)
            .Select(g => new { date = g.Key, earnings = g.Sum(e => e.InstructorShare),
                gross = g.Sum(e => e.GrossAmount) })
            .OrderBy(x => x.date).ToList();
        return Ok(new
        {
            courseId,
            courseTitle = records.FirstOrDefault()?.Course?.Title,
            grossSales = records.Sum(e => e.GrossAmount),
            platformCommission = records.Sum(e => e.PlatformFee),
            instructorEarnings = records.Sum(e => e.InstructorShare),
            refundAmount = records.Sum(e => e.PaymentOrder != null ? e.PaymentOrder.DiscountAmount : 0m),
            records = records.Count,
            byDay
        });
    }

    [HttpGet("commission")]
    public async Task<IActionResult> Commission([FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var query = dbContext.InstructorEarnings.AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.InstructorProfileId == profile.Id);
        if (from.HasValue) query = query.Where(e => e.EarnedAtUtc >= from.Value);
        if (to.HasValue) query = query.Where(e => e.EarnedAtUtc <= to.Value);
        var items = await query.GroupBy(e => e.CourseId)
            .Select(g => new
            {
                courseId = g.Key,
                courseTitle = g.First().Course != null ? g.First().Course.Title : "Unknown",
                gross = g.Sum(e => e.GrossAmount),
                commission = g.Sum(e => e.PlatformFee),
                instructorShare = g.Sum(e => e.InstructorShare)
            }).ToListAsync(cancellationToken);
        return Ok(new
        {
            totalGross = items.Sum(i => i.gross),
            totalCommission = items.Sum(i => i.commission),
            totalInstructorShare = items.Sum(i => i.instructorShare),
            byCourse = items
        });
    }

    [HttpGet("wallet")]
    public async Task<IActionResult> Wallet(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var summary = await earnings.GetSummaryAsync(profile.Id, null, null, cancellationToken);
        var reserved = await dbContext.InstructorPayouts.AsNoTracking()
            .Where(p => p.InstructorProfileId == profile.Id
                && (p.Status == PayoutStatus.Submitted || p.Status == PayoutStatus.Pending
                    || p.Status == PayoutStatus.PendingReview || p.Status == PayoutStatus.Approved
                    || p.Status == PayoutStatus.Processing))
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
        return Ok(new
        {
            currency = "USD",
            availableBalance = Math.Max(0m, summary.PendingEarnings - reserved),
            pendingBalance = reserved,
            lifetimeEarnings = summary.TotalEarnings,
            paidOut = summary.PaidEarnings
        });
    }

    [HttpGet("wallet/transactions")]
    public async Task<IActionResult> WalletTransactions(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var items = await dbContext.InstructorFinancialLedgerEntries.AsNoTracking()
            .Where(e => e.InstructorProfileId == profile.Id)
            .OrderByDescending(e => e.RecordedAtUtc).Take(200)
            .Select(e => new
            {
                e.Id, entryType = e.EntryType.ToString(), e.Amount, e.Currency,
                e.Reference, e.Description, e.RecordedAtUtc
            }).ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("payout-methods")]
    public async Task<IActionResult> PayoutMethods(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var methods = await dbContext.InstructorPayoutMethods.AsNoTracking()
            .Where(m => m.InstructorProfileId == profile.Id)
            .OrderByDescending(m => m.IsDefault).ThenBy(m => m.CreatedAtUtc)
            .Select(m => new
            {
                m.Id, m.Type, m.Status, m.ProviderName, m.MaskedDestination,
                m.Currency, m.IsDefault, m.CreatedAtUtc, m.UpdatedAtUtc
            })
            .ToListAsync(cancellationToken);
        return Ok(methods);
    }

    [HttpPost("payout-methods")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> AddPayoutMethod([FromBody] PayoutMethodRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (string.IsNullOrWhiteSpace(request.AccountHolderName)
            || string.IsNullOrWhiteSpace(request.Destination)
            || string.IsNullOrWhiteSpace(request.Country))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Required payout destination fields are missing." });
        if (!Enum.TryParse<PayoutMethodType>(request.Type, true, out var type))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown payout method type." });

        var hasDefault = await dbContext.InstructorPayoutMethods.AnyAsync(
            m => m.InstructorProfileId == profile.Id && m.IsDefault, cancellationToken);
        var masked = MaskDestination(request.Destination.Trim());
        var method = new InstructorPayoutMethod
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Type = type,
            Status = PayoutMethodStatus.PendingVerification,
            ProviderName = string.IsNullOrWhiteSpace(request.ProviderName) ? "ManualReview" : request.ProviderName.Trim(),
            AccountHolderName = request.AccountHolderName.Trim(),
            BankName = request.BankName?.Trim() ?? string.Empty,
            Country = request.Country.Trim(),
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim(),
            MaskedDestination = masked,
            ProviderDestinationToken = null,
            IsDefault = !hasDefault
        };
        dbContext.InstructorPayoutMethods.Add(method);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { method.Id, method.Status, method.MaskedDestination, method.IsDefault });
    }

    [HttpDelete("payout-methods/{methodId:guid}")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> DeletePayoutMethod(Guid methodId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var method = await dbContext.InstructorPayoutMethods
            .SingleOrDefaultAsync(m => m.Id == methodId && m.InstructorProfileId == profile.Id, cancellationToken);
        if (method is null) return NotFound();
        var inUse = await dbContext.InstructorPayouts.AnyAsync(p => p.PayoutMethodId == methodId
            && p.Status != PayoutStatus.Cancelled
            && p.Status != PayoutStatus.Rejected
            && p.Status != PayoutStatus.Failed, cancellationToken);
        if (inUse)
            return Conflict(new ProblemDetails { Status = 409, Title = "This payout method is associated with active payout requests." });
        dbContext.InstructorPayoutMethods.Remove(method);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("payout-methods/{methodId:guid}/set-default")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> SetDefaultPayoutMethod(Guid methodId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var methods = await dbContext.InstructorPayoutMethods
            .Where(m => m.InstructorProfileId == profile.Id).ToListAsync(cancellationToken);
        var selected = methods.SingleOrDefault(m => m.Id == methodId);
        if (selected is null) return NotFound();
        if (selected.Status != PayoutMethodStatus.Verified)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Only verified payout methods can be default." });
        foreach (var method in methods) method.IsDefault = method.Id == methodId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("payouts")]
    public async Task<IActionResult> Payouts([FromQuery] PayoutStatus? status,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var query = dbContext.InstructorPayouts.AsNoTracking()
            .Include(p => p.PayoutMethod)
            .Where(p => p.InstructorProfileId == profile.Id);
        if (status.HasValue) query = query.Where(p => p.Status == status.Value);
        var items = await query.OrderByDescending(p => p.RequestedAtUtc).Take(200)
            .Select(p => new
            {
                p.Id, p.Amount, p.FeeAmount, p.NetAmount, p.Currency, p.Status,
                payoutMethod = p.PayoutMethod == null ? null : p.PayoutMethod.MaskedDestination,
                p.PaymentReference, p.ProviderReference, p.RequestedAtUtc,
                p.ApprovedAtUtc, p.ProcessedAtUtc, p.CompletedAtUtc, p.CanceledAtUtc, p.RejectedAtUtc
            }).ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("payouts/{payoutId:guid}")]
    public async Task<IActionResult> PayoutDetail(Guid payoutId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var payout = await dbContext.InstructorPayouts.AsNoTracking()
            .Include(p => p.PayoutMethod).Include(p => p.Earnings).ThenInclude(e => e.Course)
            .SingleOrDefaultAsync(p => p.Id == payoutId && p.InstructorProfileId == profile.Id, cancellationToken);
        if (payout is null) return NotFound();
        var ledger = await dbContext.InstructorFinancialLedgerEntries.AsNoTracking()
            .Where(e => e.PayoutId == payoutId)
            .OrderBy(e => e.RecordedAtUtc)
            .Select(e => new
            {
                e.Id, entryType = e.EntryType.ToString(), e.Amount, e.Currency,
                e.Reference, e.Description, e.RecordedAtUtc
            }).ToListAsync(cancellationToken);
        return Ok(new
        {
            payout.Id, payout.Amount, payout.FeeAmount, payout.NetAmount, payout.Currency,
            payout.Status, payout.PaymentReference, payout.ProviderReference,
            payout.RequestedAtUtc, payout.ApprovedAtUtc, payout.ProcessedAtUtc,
            payout.CompletedAtUtc, payout.CanceledAtUtc, payout.RejectedAtUtc,
            payoutMethod = payout.PayoutMethod == null ? null : payout.PayoutMethod.MaskedDestination,
            earnings = payout.Earnings.Select(e => new
            {
                e.Id, e.CourseId, CourseTitle = e.Course != null ? e.Course.Title : "Unknown",
                e.GrossAmount, e.InstructorShare, e.Currency, e.EarnedAtUtc
            }).ToList(),
            ledger
        });
    }

    [HttpPost("payouts/request")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> RequestPayout([FromBody] FinancePayoutRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        try
        {
            var payout = await earnings.RequestPayoutAsync(profile.Id,
                new PayoutRequestInput { EarningIds = request.EarningIds, Notes = request.Notes },
                cancellationToken);
            return Ok(payout);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("payouts/{payoutId:guid}/cancel")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> CancelPayout(Guid payoutId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        try
        {
            var payout = await earnings.CancelPayoutAsync(profile.Id, payoutId, cancellationToken);
            return payout is null ? NotFound() : Ok(payout);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics([FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, [FromQuery] Guid? courseId,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var query = dbContext.InstructorEarnings.AsNoTracking()
            .Include(e => e.Course).Include(e => e.PaymentOrder)
            .Where(e => e.InstructorProfileId == profile.Id);
        if (courseId.HasValue) query = query.Where(e => e.CourseId == courseId.Value);
        if (from.HasValue) query = query.Where(e => e.EarnedAtUtc >= from.Value);
        if (to.HasValue) query = query.Where(e => e.EarnedAtUtc <= to.Value);
        var records = await query.OrderBy(e => e.EarnedAtUtc).ToListAsync(cancellationToken);
        var gross = records.Sum(e => e.GrossAmount);
        var earnings = records.Sum(e => e.InstructorShare);
        var commission = records.Sum(e => e.PlatformFee);
        var refunds = await GetRefundTotalAsync(profile.Id, cancellationToken);
        var monthly = records.GroupBy(e => new { e.EarnedAtUtc.Year, e.EarnedAtUtc.Month })
            .Select(g => new
            {
                year = g.Key.Year,
                month = g.Key.Month,
                gross = g.Sum(e => e.GrossAmount),
                earnings = g.Sum(e => e.InstructorShare),
                commission = g.Sum(e => e.PlatformFee)
            }).OrderBy(x => x.year).ThenBy(x => x.month).ToList();
        var courses = records.GroupBy(e => new { e.CourseId, Title = e.Course != null ? e.Course.Title : "Unknown" })
            .Select(g => new
            {
                courseId = g.Key.CourseId,
                title = g.Key.Title,
                gross = g.Sum(e => e.GrossAmount),
                earnings = g.Sum(e => e.InstructorShare),
                commission = g.Sum(e => e.PlatformFee),
                transactionCount = g.Count()
            }).OrderByDescending(x => x.earnings).ToList();
        return Ok(new
        {
            gross, earnings, commission, refunds,
            net = earnings - refunds,
            averagePaidEnrollment = records.Count == 0 ? (decimal?)null : Math.Round(gross / records.Count, 2),
            monthly,
            courses
        });
    }

    [HttpGet("statements")]
    public async Task<IActionResult> Statements(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var items = await dbContext.InstructorFinancialStatements.AsNoTracking()
            .Where(s => s.InstructorProfileId == profile.Id)
            .OrderByDescending(s => s.PeriodToUtc).ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("statements/generate")]
    public async Task<IActionResult> GenerateStatement([FromBody] GenerateStatementRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (request.PeriodToUtc <= request.PeriodFromUtc)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Statement end must follow statement start." });
        var earnings = await dbContext.InstructorEarnings.AsNoTracking()
            .Where(e => e.InstructorProfileId == profile.Id
                && e.EarnedAtUtc >= request.PeriodFromUtc && e.EarnedAtUtc <= request.PeriodToUtc)
            .ToListAsync(cancellationToken);
        var gross = earnings.Sum(e => e.GrossAmount);
        var commission = earnings.Sum(e => e.PlatformFee);
        var net = earnings.Sum(e => e.InstructorShare);
        var payouts = await dbContext.InstructorPayouts.AsNoTracking()
            .Where(p => p.InstructorProfileId == profile.Id
                && p.Status == PayoutStatus.Completed
                && p.CompletedAtUtc >= request.PeriodFromUtc && p.CompletedAtUtc <= request.PeriodToUtc)
            .SumAsync(p => (decimal?)p.NetAmount, cancellationToken) ?? 0m;
        var statement = new InstructorFinancialStatement
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            PeriodFromUtc = request.PeriodFromUtc,
            PeriodToUtc = request.PeriodToUtc,
            Currency = "USD",
            GrossSales = gross,
            Discounts = earnings.Sum(e => e.PaymentOrder != null ? e.PaymentOrder.DiscountAmount : 0m),
            Refunds = await GetRefundTotalAsync(profile.Id, cancellationToken),
            Fees = 0m,
            Commission = commission,
            NetEarnings = net,
            Payouts = payouts,
            ClosingBalance = Math.Max(0m, net - payouts),
            Status = "Generated"
        };
        dbContext.InstructorFinancialStatements.Add(statement);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(statement);
    }

    [HttpGet("statements/{statementId:guid}")]
    public async Task<IActionResult> StatementDetail(Guid statementId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var statement = await dbContext.InstructorFinancialStatements.AsNoTracking()
            .SingleOrDefaultAsync(s => s.Id == statementId && s.InstructorProfileId == profile.Id, cancellationToken);
        return statement is null ? NotFound() : Ok(statement);
    }

    [HttpGet("statements/{statementId:guid}/download")]
    public async Task<IActionResult> StatementDownload(Guid statementId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var statement = await dbContext.InstructorFinancialStatements.AsNoTracking()
            .SingleOrDefaultAsync(s => s.Id == statementId && s.InstructorProfileId == profile.Id, cancellationToken);
        if (statement is null) return NotFound();
        var csv = $"PeriodFromUtc,PeriodToUtc,Currency,GrossSales,Discounts,Refunds,Fees,Commission,NetEarnings,Payouts,ClosingBalance\r\n" +
            $"{statement.PeriodFromUtc:O},{statement.PeriodToUtc:O},{statement.Currency}," +
            $"{statement.GrossSales.ToString(CultureInfo.InvariantCulture)},{statement.Discounts.ToString(CultureInfo.InvariantCulture)}," +
            $"{statement.Refunds.ToString(CultureInfo.InvariantCulture)},{statement.Fees.ToString(CultureInfo.InvariantCulture)}," +
            $"{statement.Commission.ToString(CultureInfo.InvariantCulture)},{statement.NetEarnings.ToString(CultureInfo.InvariantCulture)}," +
            $"{statement.Payouts.ToString(CultureInfo.InvariantCulture)},{statement.ClosingBalance.ToString(CultureInfo.InvariantCulture)}";
        var bytes = Encoding.UTF8.GetBytes(csv);
        return File(bytes, "text/csv", $"financial-statement-{statement.Id:N}.csv");
    }

    [HttpGet("settings")]
    public async Task<IActionResult> FinancialSettings(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var settings = await dbContext.FinancialSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return Ok(new
        {
            defaultCurrency = settings?.DefaultCurrency ?? "USD",
            taxRatePercent = settings?.TaxRatePercent ?? 0m,
            invoicePrefix = settings?.InvoiceNumberPrefix,
            minimumPayoutAmount = 0m,
            maximumPayoutAmount = (decimal?)null,
            providerConfigured = false
        });
    }

    [HttpGet("refunds/{refundId:guid}")]
    public async Task<IActionResult> RefundDetail(Guid refundId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profile.Id)
            .Select(a => a.CourseId).ToListAsync(cancellationToken);
        var refund = await dbContext.Refunds.AsNoTracking()
            .Include(r => r.Invoice).ThenInclude(i => i.Lines)
            .SingleOrDefaultAsync(r => r.Id == refundId
                && r.Invoice.Lines.Any(l => l.CourseId != null && courseIds.Contains(l.CourseId.Value)),
                cancellationToken);
        if (refund is null) return NotFound();
        return Ok(new
        {
            refund.Id, refund.Status, refund.Type, refund.Reason, refund.ReasonNotes,
            refund.Amount, refund.Currency, refund.RequestedAtUtc, refund.ProcessedAtUtc,
            lines = refund.Lines.Select(l => new
            {
                l.Id, l.Amount, l.Notes
            })
        });
    }

    [HttpGet("refunds")]
    public async Task<IActionResult> Refunds(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var items = await dbContext.Refunds.AsNoTracking()
            .Include(r => r.Invoice).ThenInclude(i => i.Lines)
            .Where(r => r.Invoice.Lines.Any(l => l.CourseId != null
                && dbContext.InstructorCourseAssignments.Any(a =>
                    a.InstructorProfileId == profile.Id && a.CourseId == l.CourseId)))
            .OrderByDescending(r => r.RequestedAtUtc)
            .Select(r => new
            {
                r.Id, r.Status, r.Type, r.Reason, r.Amount, r.Currency,
                r.RequestedAtUtc, r.ProcessedAtUtc
            })
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("tax-profile")]
    public async Task<IActionResult> TaxProfile(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var tax = await dbContext.InstructorTaxProfiles.AsNoTracking()
            .SingleOrDefaultAsync(t => t.InstructorProfileId == profile.Id, cancellationToken);
        return Ok(tax);
    }

    [HttpPut("tax-profile")]
    public async Task<IActionResult> UpdateTaxProfile([FromBody] TaxProfileRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (string.IsNullOrWhiteSpace(request.CountryCode) || request.CountryCode.Trim().Length != 2)
            return BadRequest(new ProblemDetails { Status = 400, Title = "A two-letter country code is required." });
        var tax = await dbContext.InstructorTaxProfiles
            .SingleOrDefaultAsync(t => t.InstructorProfileId == profile.Id, cancellationToken);
        if (tax is null)
        {
            tax = new InstructorTaxProfile { Id = Guid.NewGuid(), InstructorProfileId = profile.Id };
            dbContext.InstructorTaxProfiles.Add(tax);
        }
        tax.CountryCode = request.CountryCode.Trim().ToUpperInvariant();
        tax.TaxResidency = request.TaxResidency?.Trim();
        tax.TaxIdentificationMasked = string.IsNullOrWhiteSpace(request.TaxIdentification)
            ? null
            : MaskDestination(request.TaxIdentification.Trim());
        tax.Status = TaxProfileStatus.Submitted;
        tax.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { tax.Id, tax.CountryCode, tax.TaxResidency, tax.TaxIdentificationMasked, tax.Status });
    }

    [HttpGet("activity")]
    public async Task<IActionResult> Activity(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var items = await dbContext.InstructorFinancialAuditEvents.AsNoTracking()
            .Where(e => e.InstructorProfileId == profile.Id)
            .OrderByDescending(e => e.OccurredAtUtc).Take(200)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("reports/transactions")]
    public async Task<IActionResult> TransactionReport(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var items = await dbContext.InstructorEarnings.AsNoTracking()
            .Include(e => e.Course).Include(e => e.PaymentOrder)
            .Where(e => e.InstructorProfileId == profile.Id)
            .OrderByDescending(e => e.EarnedAtUtc)
            .ToListAsync(cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("TransactionReference,Date,Course,GrossAmount,PlatformCommission,InstructorEarnings,Currency");
        foreach (var earning in items)
        {
            builder.AppendLine(string.Join(',',
                Escape(earning.PaymentOrder?.OrderNumber ?? earning.PaymentOrderId.ToString()),
                Escape(earning.EarnedAtUtc.ToString("O")),
                Escape(earning.Course?.Title ?? "Unknown"),
                earning.GrossAmount.ToString(CultureInfo.InvariantCulture),
                earning.PlatformFee.ToString(CultureInfo.InvariantCulture),
                earning.InstructorShare.ToString(CultureInfo.InvariantCulture),
                Escape(earning.Currency)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
        return File(bytes, "text/csv", $"financial-transactions-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private async Task<decimal> GetRefundTotalAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        var courseIds = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == instructorProfileId)
            .Select(a => a.CourseId).ToListAsync(cancellationToken);
        return await dbContext.Refunds.AsNoTracking()
            .Where(r => r.Status == RefundStatus.Processed
                && r.Invoice.Lines.Any(l => l.CourseId != null && courseIds.Contains(l.CourseId.Value)))
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
    }

    private async Task<InstructorProfile?> GetProfileAsync(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId)
            ? await profiles.GetByUserIdAsync(userId, cancellationToken)
            : null;
    }

    private static string MaskDestination(string destination)
    {
        var digits = new string(destination.Where(char.IsDigit).ToArray());
        var suffix = digits.Length <= 4 ? digits : digits[^4..];
        return $"•••• {suffix}";
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny([',', '"', '\r', '\n']) < 0) return value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    public sealed record InstructorFinanceTransaction(Guid TransactionId, string Reference,
        DateTimeOffset DateUtc, Guid CourseId, string CourseTitle, string PaymentStatus,
        decimal GrossAmount, decimal Discount, decimal Refund, decimal PlatformCommission,
        decimal InstructorShare, string Currency);

    public sealed record PayoutMethodRequest(string Type, string ProviderName, string AccountHolderName,
        string? BankName, string Country, string Currency, string Destination);

    public sealed record FinancePayoutRequest(List<Guid>? EarningIds, string? Notes);

    public sealed record GenerateStatementRequest(DateTimeOffset PeriodFromUtc, DateTimeOffset PeriodToUtc);

    public sealed record TaxProfileRequest(string CountryCode, string? TaxResidency, string? TaxIdentification);
}
