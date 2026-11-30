using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/memberships")]
[Authorize(Policy = "subscriptions.view")]
public sealed class AdminMembershipsController(
    ApplicationDbContext dbContext,
    SubscriptionService subscriptions) : ControllerBase
{
    [HttpGet("plans")]
    public async Task<IActionResult> Plans(CancellationToken cancellationToken)
    {
        var plans = await dbContext.MembershipPlans.AsNoTracking()
            .Include(p => p.IncludedCourses)
            .OrderBy(p => p.SortOrder)
            .ToListAsync(cancellationToken);
        return Ok(plans.Select(plan => new
        {
            plan.Id,
            plan.Name,
            plan.Slug,
            plan.Tagline,
            plan.Description,
            plan.MonthlyPrice,
            plan.YearlyPrice,
            plan.Currency,
            plan.FeaturesJson,
            plan.LearningResourcesJson,
            plan.TrialDays,
            plan.AccessLimit,
            plan.CertificateEligible,
            plan.IsFeatured,
            plan.IsActive,
            status = plan.Status.ToString(),
            plan.CtaLabel,
            plan.SortOrder,
            includedCourseIds = plan.IncludedCourses.Select(c => c.CourseId)
        }));
    }

    [HttpPost("plans")]
    [Authorize(Policy = "subscriptions.manage")]
    public async Task<IActionResult> CreatePlan([FromBody] PlanRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Slug))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Name and slug are required." });

        var exists = await dbContext.MembershipPlans.AnyAsync(p => p.Slug == request.Slug, cancellationToken);
        if (exists) return Conflict(new ProblemDetails { Status = 409, Title = "A plan with this slug already exists." });

        var plan = new MembershipPlan();
        Apply(plan, request);
        dbContext.MembershipPlans.Add(plan);
        await ReplaceIncludedAsync(plan, request.IncludedCourseIds, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(Plans), new { plan.Id }, new { plan.Id });
    }

    [HttpPut("plans/{id:guid}")]
    [Authorize(Policy = "subscriptions.manage")]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] PlanRequest request, CancellationToken cancellationToken)
    {
        var plan = await dbContext.MembershipPlans.Include(p => p.IncludedCourses)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Plan not found.");
        Apply(plan, request);
        await ReplaceIncludedAsync(plan, request.IncludedCourseIds, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { plan.Id });
    }

    [HttpPost("plans/{id:guid}/archive")]
    [Authorize(Policy = "subscriptions.manage")]
    public async Task<IActionResult> ArchivePlan(Guid id, CancellationToken cancellationToken)
    {
        var plan = await dbContext.MembershipPlans.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (plan is null) return NotFound();
        plan.Status = PlanStatus.Archived;
        plan.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { plan.Id, status = plan.Status.ToString() });
    }

    [HttpGet("subscriptions")]
    public async Task<IActionResult> Subscriptions(
        [FromQuery] string? search,
        [FromQuery] SubscriptionStatus? status,
        [FromQuery] Guid? planId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Include(s => s.Student)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.Student.Email.Contains(term) || s.Plan.Name.Contains(term));
        }
        if (status is SubscriptionStatus value) query = query.Where(s => s.Status == value);
        if (planId is Guid id) query = query.Where(s => s.MembershipPlanId == id);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(s => s.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(s => new
            {
                s.Id,
                studentId = s.StudentUserId,
                studentName = (s.Student.FirstName + " " + s.Student.LastName).Trim(),
                studentEmail = s.Student.Email,
                planName = s.Plan.Name,
                status = s.Status.ToString(),
                interval = s.BillingInterval.ToString(),
                s.Price,
                s.Currency,
                s.CurrentPeriodStartUtc,
                s.CurrentPeriodEndUtc,
                s.TrialEndsAtUtc,
                s.CancelAtPeriodEnd,
                s.GracePeriodEndsAtUtc,
                s.FailedPaymentCount,
                s.AutoRenew,
                s.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("subscriptions/{id:guid}")]
    public async Task<IActionResult> Subscription(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await dbContext.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Include(s => s.Student)
            .Include(s => s.Invoices)
            .Include(s => s.Events)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (subscription is null) return NotFound();

        return Ok(new
        {
            subscription.Id,
            studentId = subscription.StudentUserId,
            studentName = (subscription.Student.FirstName + " " + subscription.Student.LastName).Trim(),
            studentEmail = subscription.Student.Email,
            planName = subscription.Plan.Name,
            status = subscription.Status.ToString(),
            interval = subscription.BillingInterval.ToString(),
            subscription.Price,
            subscription.Currency,
            subscription.CurrentPeriodStartUtc,
            subscription.CurrentPeriodEndUtc,
            subscription.TrialEndsAtUtc,
            subscription.CancelAtPeriodEnd,
            subscription.CancelledAtUtc,
            subscription.PausedAtUtc,
            subscription.GracePeriodEndsAtUtc,
            subscription.FailedPaymentCount,
            subscription.AutoRenew,
            subscription.CreatedAtUtc,
            invoices = subscription.Invoices.OrderByDescending(i => i.IssuedAtUtc).Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                i.Amount,
                i.Currency,
                status = i.Status.ToString(),
                i.BillingPeriodStartUtc,
                i.BillingPeriodEndUtc,
                i.IssuedAtUtc,
                i.PaidAtUtc,
                i.AttemptCount,
                i.FailureReason
            }),
            events = subscription.Events.OrderByDescending(e => e.CreatedAtUtc).Select(e => new
            {
                e.Id,
                type = e.Type.ToString(),
                e.Description,
                e.Amount,
                e.Currency,
                e.CreatedAtUtc
            })
        });
    }

    [HttpPost("subscriptions/{id:guid}/cancel")]
    [Authorize(Policy = "subscriptions.manage")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelRequest request, CancellationToken cancellationToken)
    {
        var subscription = await dbContext.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (subscription is null) return NotFound();
        var result = await subscriptions.CancelAsync(subscription.StudentUserId, id, request.Immediate, TryGetUserId(), cancellationToken);
        return Ok(new { result.Id, status = result.Status.ToString(), result.CancelAtPeriodEnd });
    }

    [HttpPost("subscriptions/{id:guid}/pause")]
    [Authorize(Policy = "subscriptions.manage")]
    public async Task<IActionResult> Pause(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await dbContext.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (subscription is null) return NotFound();
        var result = await subscriptions.PauseAsync(subscription.StudentUserId, id, TryGetUserId(), cancellationToken);
        return Ok(new { result.Id, status = result.Status.ToString() });
    }

    [HttpPost("subscriptions/{id:guid}/resume")]
    [Authorize(Policy = "subscriptions.manage")]
    public async Task<IActionResult> Resume(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await dbContext.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (subscription is null) return NotFound();
        var result = await subscriptions.ResumeAsync(subscription.StudentUserId, id, TryGetUserId(), cancellationToken);
        return Ok(new { result.Id, status = result.Status.ToString() });
    }

    [HttpPost("subscriptions/{id:guid}/expire")]
    [Authorize(Policy = "subscriptions.manage")]
    public async Task<IActionResult> Expire(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await dbContext.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (subscription is null) return NotFound();
        subscription.Status = SubscriptionStatus.Expired;
        subscription.UpdatedAtUtc = DateTimeOffset.UtcNow;
        dbContext.SubscriptionEvents.Add(new SubscriptionEvent
        {
            Id = Guid.NewGuid(),
            SubscriptionId = id,
            Type = SubscriptionEventType.Expired,
            Description = "Subscription expired by an administrator.",
            ActorUserId = TryGetUserId(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { subscription.Id, status = subscription.Status.ToString() });
    }

    [HttpGet("users/{userId:guid}/subscriptions")]
    public async Task<IActionResult> UserSubscriptions(Guid userId, CancellationToken cancellationToken)
    {
        var list = await dbContext.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.StudentUserId == userId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new
            {
                s.Id,
                planName = s.Plan.Name,
                status = s.Status.ToString(),
                interval = s.BillingInterval.ToString(),
                s.Price,
                s.Currency,
                s.CurrentPeriodStartUtc,
                s.CurrentPeriodEndUtc,
                s.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
        return Ok(list);
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices(
        [FromQuery] SubscriptionInvoiceStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.SubscriptionInvoices.AsNoTracking().AsQueryable();
        if (status is SubscriptionInvoiceStatus value) query = query.Where(i => i.Status == value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(i => i.IssuedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                subscriptionId = i.SubscriptionId,
                i.Amount,
                i.Currency,
                status = i.Status.ToString(),
                i.BillingPeriodStartUtc,
                i.BillingPeriodEndUtc,
                i.IssuedAtUtc,
                i.DueAtUtc,
                i.PaidAtUtc,
                i.AttemptCount,
                i.NextRetryAtUtc,
                i.FailureReason
            })
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports(CancellationToken cancellationToken)
    {
        var byStatus = await dbContext.Subscriptions.AsNoTracking()
            .GroupBy(s => s.Status)
            .Select(g => new { status = g.Key.ToString(), count = g.Count() })
            .ToListAsync(cancellationToken);

        var byPlan = await dbContext.Subscriptions.AsNoTracking()
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing || s.Status == SubscriptionStatus.PastDue)
            .GroupBy(s => s.Plan.Name)
            .Select(g => new { plan = g.Key, count = g.Count() })
            .ToListAsync(cancellationToken);

        var active = await dbContext.Subscriptions.AsNoTracking()
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing)
            .Select(s => new { s.Price, s.BillingInterval })
            .ToListAsync(cancellationToken);
        var monthlyRecurring = active.Sum(s => s.BillingInterval == BillingInterval.Annual ? s.Price / 12m : s.Price);

        var outstandingInvoices = await dbContext.SubscriptionInvoices.AsNoTracking()
            .CountAsync(i => i.Status == SubscriptionInvoiceStatus.Open, cancellationToken);

        return Ok(new
        {
            totalSubscriptions = await dbContext.Subscriptions.AsNoTracking().CountAsync(cancellationToken),
            byStatus,
            byPlan,
            monthlyRecurringRevenue = Math.Round(monthlyRecurring, 2),
            outstandingInvoices
        });
    }

    [HttpGet("export")]
    [Authorize(Policy = "subscriptions.export")]
    public async Task<IActionResult> Export([FromQuery] SubscriptionStatus? status, CancellationToken cancellationToken)
    {
        var query = dbContext.Subscriptions.AsNoTracking().Include(s => s.Plan).Include(s => s.Student).AsQueryable();
        if (status is SubscriptionStatus value) query = query.Where(s => s.Status == value);

        var rows = await query.OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new
            {
                StudentEmail = s.Student.Email,
                Plan = s.Plan.Name,
                Status = s.Status.ToString(),
                Interval = s.BillingInterval.ToString(),
                s.Price,
                s.Currency,
                s.CurrentPeriodStartUtc,
                s.CurrentPeriodEndUtc,
                s.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("StudentEmail,Plan,Status,Interval,Price,Currency,PeriodStart,PeriodEnd,CreatedAt");
        foreach (var row in rows)
            csv.AppendLine(string.Join(",",
                Csv(row.StudentEmail), Csv(row.Plan), row.Status, row.Interval, row.Price, row.Currency,
                row.CurrentPeriodStartUtc.ToString("o"), row.CurrentPeriodEndUtc.ToString("o"), row.CreatedAtUtc.ToString("o")));
        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", $"subscriptions-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private Guid? TryGetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;

    private static void Apply(MembershipPlan plan, PlanRequest request)
    {
        plan.Name = request.Name.Trim();
        plan.Slug = request.Slug.Trim();
        plan.Tagline = request.Tagline?.Trim() ?? string.Empty;
        plan.Description = request.Description?.Trim() ?? string.Empty;
        plan.MonthlyPrice = request.MonthlyPrice;
        plan.YearlyPrice = request.YearlyPrice;
        plan.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim();
        plan.FeaturesJson = string.IsNullOrWhiteSpace(request.FeaturesJson) ? "[]" : request.FeaturesJson;
        plan.LearningResourcesJson = string.IsNullOrWhiteSpace(request.LearningResourcesJson) ? "[]" : request.LearningResourcesJson;
        plan.TrialDays = request.TrialDays < 0 ? 0 : request.TrialDays;
        plan.AccessLimit = request.AccessLimit is < 0 ? null : request.AccessLimit;
        plan.CertificateEligible = request.CertificateEligible;
        plan.IsFeatured = request.IsFeatured;
        plan.CtaLabel = string.IsNullOrWhiteSpace(request.CtaLabel) ? "Choose plan" : request.CtaLabel.Trim();
        plan.SortOrder = request.SortOrder;
        plan.Status = Enum.TryParse<PlanStatus>(request.Status, ignoreCase: true, out var status) ? status : PlanStatus.Active;
        plan.IsActive = plan.Status == PlanStatus.Active;
    }

    private async Task ReplaceIncludedAsync(MembershipPlan plan, IReadOnlyList<Guid>? courseIds, CancellationToken cancellationToken)
    {
        if (courseIds is null) return;
        var existing = await dbContext.MembershipPlanCourses
            .Where(c => c.MembershipPlanId == plan.Id)
            .ToListAsync(cancellationToken);
        dbContext.MembershipPlanCourses.RemoveRange(existing);
        foreach (var courseId in courseIds.Distinct())
            dbContext.MembershipPlanCourses.Add(new MembershipPlanCourse
            {
                Id = Guid.NewGuid(),
                MembershipPlanId = plan.Id,
                CourseId = courseId
            });
    }

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    public sealed record PlanRequest(
        string Name,
        string Slug,
        string? Tagline,
        string? Description,
        decimal MonthlyPrice,
        decimal? YearlyPrice,
        string? Currency,
        string? FeaturesJson,
        string? LearningResourcesJson,
        int TrialDays,
        int? AccessLimit,
        bool CertificateEligible,
        bool IsFeatured,
        string? CtaLabel,
        int SortOrder,
        string? Status,
        IReadOnlyList<Guid>? IncludedCourseIds);

    public sealed record CancelRequest(bool Immediate = false);
}