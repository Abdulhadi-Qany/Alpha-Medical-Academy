using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/memberships")]
[Authorize]
public sealed class MembershipsController(
    ApplicationDbContext dbContext,
    SubscriptionService subscriptions) : ControllerBase
{
    [HttpGet("plans")]
    [AllowAnonymous]
    public async Task<IActionResult> Plans(CancellationToken cancellationToken)
    {
        var plans = await dbContext.MembershipPlans.AsNoTracking()
            .Where(p => p.IsActive && p.Status == PlanStatus.Active)
            .OrderBy(p => p.SortOrder)
            .ToListAsync(cancellationToken);

        var responses = new List<object>();
        foreach (var plan in plans)
        {
            var included = await dbContext.MembershipPlanCourses.AsNoTracking()
                .Where(c => c.MembershipPlanId == plan.Id)
                .Select(c => c.CourseId)
                .ToListAsync(cancellationToken);
            responses.Add(ToPlan(plan, included));
        }
        return Ok(responses);
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await subscriptions.GetAccessAsync(userId, cancellationToken));
    }

    [HttpGet("me/entitlements")]
    public async Task<IActionResult> Entitlements(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var access = await subscriptions.GetAccessAsync(userId, cancellationToken);
        return Ok(new
        {
            access.IsEntitled,
            access.PlanName,
            access.PlanSlug,
            access.Status,
            access.CurrentPeriodEndUtc,
            access.GracePeriodEndsAtUtc,
            access.CertificateEligible,
            access.AccessLimit,
            access.IncludedCourseCount,
            canAccessAllCourses = access.AccessLimit is null,
            canPause = access.CanPause
        });
    }

    [HttpGet("me/history")]
    public async Task<IActionResult> History(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var history = await subscriptions.GetHistoryAsync(userId, cancellationToken);
        return Ok(history.Select(s => new
        {
            s.Id,
            planName = s.Plan.Name,
            planSlug = s.Plan.Slug,
            status = s.Status.ToString(),
            interval = s.BillingInterval.ToString(),
            s.Price,
            s.Currency,
            s.CurrentPeriodStartUtc,
            s.CurrentPeriodEndUtc,
            s.TrialEndsAtUtc,
            s.CancelAtPeriodEnd,
            s.CancelledAtUtc,
            s.PausedAtUtc,
            s.GracePeriodEndsAtUtc,
            s.AutoRenew,
            pendingPlanName = s.PendingPlan != null ? s.PendingPlan.Name : null,
            s.PendingChangeAtUtc,
            s.CreatedAtUtc
        }));
    }

    [HttpGet("me/invoices")]
    public async Task<IActionResult> Invoices(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var invoices = await subscriptions.GetInvoicesAsync(userId, cancellationToken);
        return Ok(invoices.Select(i => new
        {
            i.Id,
            i.InvoiceNumber,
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
            i.FailureReason,
            i.PaymentOrderId
        }));
    }

    [HttpPost("subscribe")]
    public async Task<IActionResult> Subscribe([FromBody] SubscribeRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var interval = Enum.TryParse<BillingInterval>(request.Interval, ignoreCase: true, out var parsed)
                ? parsed
                : BillingInterval.Monthly;
            var result = await subscriptions.SubscribeAsync(userId, request.PlanId, interval, cancellationToken);
            return Ok(ToOrder(result));
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("me/upgrade")]
    public async Task<IActionResult> Upgrade([FromBody] PlanRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var current = await subscriptions.GetCurrentAsync(userId, cancellationToken);
            if (current is null) return NotFound();
            var result = await subscriptions.UpgradeAsync(userId, current.Id, request.PlanId, cancellationToken);
            return Ok(ToChange(result));
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("me/downgrade")]
    public async Task<IActionResult> Downgrade([FromBody] PlanRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var current = await subscriptions.GetCurrentAsync(userId, cancellationToken);
            if (current is null) return NotFound();
            var subscription = await subscriptions.DowngradeAsync(userId, current.Id, request.PlanId, cancellationToken);
            return Ok(new { subscription.Id, status = subscription.Status.ToString(), pendingPlanId = subscription.PendingPlanId, pendingChangeAtUtc = subscription.PendingChangeAtUtc });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("me/cancel")]
    public async Task<IActionResult> Cancel([FromBody] CancelRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var current = await subscriptions.GetCurrentAsync(userId, cancellationToken);
            if (current is null) return NotFound();
            var subscription = await subscriptions.CancelAsync(userId, current.Id, request.Immediate, userId, cancellationToken);
            return Ok(new { subscription.Id, status = subscription.Status.ToString(), cancelAtPeriodEnd = subscription.CancelAtPeriodEnd, currentPeriodEndUtc = subscription.CurrentPeriodEndUtc });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("me/pause")]
    public async Task<IActionResult> Pause(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var current = await subscriptions.GetCurrentAsync(userId, cancellationToken);
            if (current is null) return NotFound();
            var subscription = await subscriptions.PauseAsync(userId, current.Id, userId, cancellationToken);
            return Ok(new { subscription.Id, status = subscription.Status.ToString() });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("me/resume")]
    public async Task<IActionResult> Resume(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var current = await subscriptions.GetCurrentAsync(userId, cancellationToken);
            if (current is null) return NotFound();
            var subscription = await subscriptions.ResumeAsync(userId, current.Id, userId, cancellationToken);
            return Ok(new { subscription.Id, status = subscription.Status.ToString(), currentPeriodEndUtc = subscription.CurrentPeriodEndUtc });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("me/reactivate")]
    public async Task<IActionResult> Reactivate(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var current = await subscriptions.GetCurrentAsync(userId, cancellationToken);
            if (current is null) return NotFound();
            var result = await subscriptions.ReactivateAsync(userId, current.Id, cancellationToken);
            return Ok(ToOrder(result));
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("me/renew")]
    public async Task<IActionResult> Renew(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var current = await subscriptions.GetCurrentAsync(userId, cancellationToken);
            if (current is null) return NotFound();
            var result = await subscriptions.RenewAsync(userId, current.Id, cancellationToken);
            return Ok(ToChange(result));
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private bool TryGetUserId(out Guid userId)
        => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static object ToOrder(SubscribeResult result) => new
    {
        subscriptionId = result.Subscription.Id,
        orderId = result.Order.Id,
        orderNumber = result.Order.OrderNumber,
        amount = result.Order.TotalAmount,
        currency = result.Order.Currency,
        status = result.Subscription.Status.ToString()
    };

    private static object ToChange(PlanChangeResult result) => new
    {
        subscriptionId = result.Subscription.Id,
        status = result.Subscription.Status.ToString(),
        orderId = result.Order?.Id,
        orderNumber = result.Order?.OrderNumber,
        amount = result.Order?.TotalAmount,
        currency = result.Order?.Currency
    };

    private static object ToPlan(MembershipPlan plan, IReadOnlyCollection<Guid> included) => new
    {
        plan.Id,
        plan.Name,
        plan.Slug,
        plan.Tagline,
        plan.Description,
        plan.MonthlyPrice,
        plan.YearlyPrice,
        plan.Currency,
        features = ParseList(plan.FeaturesJson),
        learningResources = ParseList(plan.LearningResourcesJson),
        plan.TrialDays,
        plan.AccessLimit,
        plan.CertificateEligible,
        plan.IsFeatured,
        plan.CtaLabel,
        plan.SortOrder,
        includedCourseIds = included
    };

    private static IReadOnlyList<string> ParseList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string>();
        try { return System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>(); }
        catch (System.Text.Json.JsonException) { return Array.Empty<string>(); }
    }

    public sealed record SubscribeRequest(Guid PlanId, string? Interval = null);
    public sealed record PlanRequest(Guid PlanId);
    public sealed record CancelRequest(bool Immediate = false);
}