using System.Text.Json;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Subscriptions;

public sealed record MembershipAccess(
    bool HasMembership,
    string? PlanName,
    string? PlanSlug,
    string? Status,
    BillingInterval? Interval,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CurrentPeriodStartUtc,
    DateTimeOffset? CurrentPeriodEndUtc,
    DateTimeOffset? TrialEndsAtUtc,
    DateTimeOffset? GracePeriodEndsAtUtc,
    bool IsEntitled,
    bool AutoRenew,
    bool CancelAtPeriodEnd,
    bool CanPause,
    bool CertificateEligible,
    int? AccessLimit,
    int IncludedCourseCount,
    string? PendingPlanName,
    DateTimeOffset? PendingChangeAtUtc,
    IReadOnlyList<string> Features,
    IReadOnlyList<string> LearningResources);

public sealed record SubscribeResult(Subscription Subscription, PaymentOrder Order);

public sealed record PlanChangeResult(Subscription Subscription, PaymentOrder? Order);

public sealed class SubscriptionService(
    ApplicationDbContext dbContext,
    IEmailSender emailSender,
    IOptions<SubscriptionOptions> subscriptionOptions,
    IOptions<PaymentOptions> paymentOptions,
    Services.Notifications.INotificationService? notifications = null) : IPaymentIntegration
{
    private readonly SubscriptionOptions _options = subscriptionOptions.Value;
    private readonly PaymentOptions _payment = paymentOptions.Value;

    // ---- Entitlement resolution (single source of truth for access decisions) ----

    // Access is granted only while the subscription is current, or within an explicit grace period
    // after a failed renewal. Expired, cancelled, paused, and unpaid subscriptions never grant access.
    public static bool IsEntitled(Subscription? subscription, DateTimeOffset now)
    {
        if (subscription is null) return false;
        switch (subscription.Status)
        {
            case SubscriptionStatus.PendingPayment:
            case SubscriptionStatus.Paused:
            case SubscriptionStatus.Cancelled:
            case SubscriptionStatus.Expired:
                return false;
            case SubscriptionStatus.Trialing:
                return now <= (subscription.TrialEndsAtUtc ?? subscription.CurrentPeriodEndUtc);
            case SubscriptionStatus.Active:
            case SubscriptionStatus.PastDue:
                break;
        }

        if (now <= subscription.CurrentPeriodEndUtc) return true;

        // Past due: access continues only through the grace period.
        return subscription.Status == SubscriptionStatus.PastDue
            && subscription.GracePeriodEndsAtUtc is { } grace
            && now <= grace;
    }

    public async Task<MembershipAccess> GetAccessAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var subscription = await dbContext.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.StudentUserId == studentId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (subscription is null)
        {
            return new MembershipAccess(false, null, null, null, null, null, null, null, null, null,
                false, false, false, _options.AllowPause, false, null, 0, null, null,
                Array.Empty<string>(), Array.Empty<string>());
        }

        var plan = subscription.Plan;
        var includedCount = plan.AccessLimit is null
            ? 0
            : await dbContext.MembershipPlanCourses.AsNoTracking()
                .CountAsync(c => c.MembershipPlanId == plan.Id, cancellationToken);

        var pendingPlanName = subscription.PendingPlanId is { } pendingId
            ? await dbContext.MembershipPlans.AsNoTracking()
                .Where(p => p.Id == pendingId).Select(p => p.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new MembershipAccess(
            HasMembership: true,
            PlanName: plan.Name,
            PlanSlug: plan.Slug,
            Status: subscription.Status.ToString(),
            Interval: subscription.BillingInterval,
            StartedAtUtc: subscription.CreatedAtUtc,
            CurrentPeriodStartUtc: subscription.CurrentPeriodStartUtc,
            CurrentPeriodEndUtc: subscription.CurrentPeriodEndUtc,
            TrialEndsAtUtc: subscription.TrialEndsAtUtc,
            GracePeriodEndsAtUtc: subscription.GracePeriodEndsAtUtc,
            IsEntitled: IsEntitled(subscription, DateTimeOffset.UtcNow),
            AutoRenew: subscription.AutoRenew,
            CancelAtPeriodEnd: subscription.CancelAtPeriodEnd,
            CanPause: _options.AllowPause,
            CertificateEligible: plan.CertificateEligible,
            AccessLimit: plan.AccessLimit,
            IncludedCourseCount: includedCount,
            PendingPlanName: pendingPlanName,
            PendingChangeAtUtc: subscription.PendingChangeAtUtc,
            Features: ParseList(plan.FeaturesJson),
            LearningResources: ParseList(plan.LearningResourcesJson));
    }

    public async Task<bool> IsEntitledAsync(Guid studentId, CancellationToken cancellationToken)
        => IsEntitled(await GetCurrentAsync(studentId, cancellationToken), DateTimeOffset.UtcNow);

    public async Task<bool> IsCertificateEligibleAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var access = await GetAccessAsync(studentId, cancellationToken);
        return access.IsEntitled && access.CertificateEligible;
    }

    // A subscription grants access to a course when it covers all courses, or the course is explicitly included.
    public async Task<bool> CanAccessCourseAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var subscription = await GetCurrentAsync(studentId, cancellationToken);
        if (!IsEntitled(subscription, DateTimeOffset.UtcNow)) return false;
        if (subscription!.Plan.AccessLimit is null) return true;

        return await dbContext.MembershipPlanCourses.AsNoTracking()
            .AnyAsync(c => c.MembershipPlanId == subscription.MembershipPlanId && c.CourseId == courseId, cancellationToken);
    }

    public async Task<Subscription?> GetCurrentAsync(Guid studentId, CancellationToken cancellationToken)
        => await dbContext.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.StudentUserId == studentId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Subscription>> GetHistoryAsync(Guid studentId, CancellationToken cancellationToken)
        => await dbContext.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .Where(s => s.StudentUserId == studentId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SubscriptionInvoice>> GetInvoicesAsync(Guid studentId, CancellationToken cancellationToken)
        => await dbContext.SubscriptionInvoices.AsNoTracking()
            .Where(i => i.Subscription!.StudentUserId == studentId)
            .OrderByDescending(i => i.IssuedAtUtc)
            .ToListAsync(cancellationToken);

    // ---- Lifecycle ----

    public async Task<SubscribeResult> SubscribeAsync(Guid studentId, Guid planId, BillingInterval interval, CancellationToken cancellationToken)
    {
        var plan = await dbContext.MembershipPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == planId && p.IsActive && p.Status == PlanStatus.Active, cancellationToken)
            ?? throw new InvalidOperationException("The selected membership plan is unavailable.");

        var current = await GetCurrentAsync(studentId, cancellationToken);
        if (current is not null && current.Status is SubscriptionStatus.Active or SubscriptionStatus.Trialing or SubscriptionStatus.PastDue)
            throw new InvalidOperationException("You already have an active subscription. Manage it from your membership page.");

        // Check for active approved scholarship
        var now = DateTimeOffset.UtcNow;
        var scholarshipApplications = await dbContext.ScholarshipApplications
            .Include(sa => sa.Scholarship)
            .Where(sa => sa.StudentUserId == studentId
                && sa.Status == ScholarshipApplicationStatus.Approved
                && sa.Scholarship.Status == ScholarshipStatus.Active)
            .OrderByDescending(sa => sa.Scholarship.CoveragePercent)
            .ToListAsync(cancellationToken);

        var scholarshipApplication = scholarshipApplications
            .FirstOrDefault(sa => sa.Scholarship.StartsAtUtc <= now && sa.Scholarship.EndsAtUtc >= now);

        var price = PriceFor(plan, interval);
        decimal discountPercent = 0m;
        if (scholarshipApplication != null)
        {
            discountPercent = Math.Min(scholarshipApplication.AwardedPercent ?? scholarshipApplication.Scholarship.CoveragePercent, 100m);
        }

        var finalPrice = Math.Round(price * (100m - discountPercent) / 100m, 2);
        var subscriptionStatus = finalPrice == 0m ? SubscriptionStatus.Active : SubscriptionStatus.PendingPayment;

        var subscription = new Subscription
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            MembershipPlanId = plan.Id,
            Status = subscriptionStatus,
            BillingInterval = interval,
            Price = finalPrice,
            Currency = plan.Currency,
            CurrentPeriodStartUtc = now,
            CurrentPeriodEndUtc = AddInterval(now, interval),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.Subscriptions.Add(subscription);
        AddEvent(subscription, SubscriptionEventType.Created, $"Subscription to {plan.Name} ({interval}) created.", finalPrice, plan.Currency, null);

        var order = await CreateOrderAsync(subscription, plan, finalPrice, $"Membership: {plan.Name} ({interval})", cancellationToken);
        var invoice = CreateInvoice(subscription, finalPrice, subscription.CurrentPeriodStartUtc, subscription.CurrentPeriodEndUtc);
        invoice.PaymentOrderId = order.Id;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SubscribeResult(subscription, order);
    }

    public async Task<PlanChangeResult> UpgradeAsync(Guid studentId, Guid subscriptionId, Guid newPlanId, CancellationToken cancellationToken)
    {
        var subscription = await LoadOwnedAsync(studentId, subscriptionId, cancellationToken);
        if (subscription.Status is SubscriptionStatus.Cancelled or SubscriptionStatus.Expired)
            throw new InvalidOperationException("This subscription cannot be upgraded in its current state.");
        if (subscription.MembershipPlanId == newPlanId)
            throw new InvalidOperationException("You are already on this plan.");

        var newPlan = await dbContext.MembershipPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == newPlanId && p.IsActive && p.Status == PlanStatus.Active, cancellationToken)
            ?? throw new InvalidOperationException("The target membership plan is unavailable.");

        var now = DateTimeOffset.UtcNow;
        var currentPrice = subscription.Price;
        var newPrice = PriceFor(newPlan, subscription.BillingInterval);
        var delta = newPrice - currentPrice;

        // For pending subscriptions, update the order amount to reflect new price
        if (subscription.Status == SubscriptionStatus.PendingPayment)
        {
            subscription.MembershipPlanId = newPlan.Id;
            subscription.Price = newPrice;
            subscription.UpdatedAtUtc = now;
            AddEvent(subscription, SubscriptionEventType.Upgraded, $"Plan changed to {newPlan.Name} before payment.", delta, subscription.Currency, null);

            // Update the pending order amount
            var pendingOrder = await dbContext.PaymentOrders
                .FirstOrDefaultAsync(o => o.SubscriptionId == subscription.Id && o.Status == OrderStatus.Pending, cancellationToken);
            if (pendingOrder != null)
            {
                var tax = Math.Round(newPrice * _payment.TaxRatePercent / 100m, 2);
                pendingOrder.TotalAmount = newPrice + tax;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return new PlanChangeResult(subscription, null);
        }

        // A downgrade in price is handled as a scheduled change; an upgrade charges the prorated difference.
        if (delta <= 0 || !_options.ProrationEnabled)
        {
            subscription.MembershipPlanId = newPlan.Id;
            subscription.Price = newPrice;
            subscription.PendingPlanId = null;
            subscription.PendingChangeAtUtc = null;
            subscription.UpdatedAtUtc = now;
            AddEvent(subscription, SubscriptionEventType.Upgraded, $"Plan changed to {newPlan.Name}.", delta, subscription.Currency, null);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new PlanChangeResult(subscription, null);
        }

        var periodLength = subscription.CurrentPeriodEndUtc - subscription.CurrentPeriodStartUtc;
        var remaining = subscription.CurrentPeriodEndUtc - now;
        var factor = periodLength <= TimeSpan.Zero ? 0m : Math.Clamp((decimal)(remaining / periodLength), 0m, 1m);
        var prorated = Math.Round(delta * factor, 2);
        if (prorated <= 0m)
        {
            subscription.MembershipPlanId = newPlan.Id;
            subscription.Price = newPrice;
            subscription.UpdatedAtUtc = now;
            AddEvent(subscription, SubscriptionEventType.Upgraded, $"Plan changed to {newPlan.Name}.", 0m, subscription.Currency, null);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new PlanChangeResult(subscription, null);
        }

        subscription.PendingPlanId = newPlan.Id;
        subscription.PendingChangeAtUtc = now;
        subscription.UpdatedAtUtc = now;
        AddEvent(subscription, SubscriptionEventType.Upgraded, $"Upgrade to {newPlan.Name} pending payment of the prorated difference.", prorated, subscription.Currency, null);
        var order = await CreateOrderAsync(subscription, newPlan, prorated, $"Prorated upgrade to {newPlan.Name}", cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new PlanChangeResult(subscription, order);
    }

    public async Task<Subscription> DowngradeAsync(Guid studentId, Guid subscriptionId, Guid newPlanId, CancellationToken cancellationToken)
    {
        var subscription = await LoadOwnedAsync(studentId, subscriptionId, cancellationToken);
        if (subscription.Status is SubscriptionStatus.Cancelled or SubscriptionStatus.Expired or SubscriptionStatus.PendingPayment)
            throw new InvalidOperationException("This subscription cannot be changed in its current state.");
        if (subscription.MembershipPlanId == newPlanId)
            throw new InvalidOperationException("You are already on this plan.");

        var newPlan = await dbContext.MembershipPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == newPlanId && p.IsActive && p.Status == PlanStatus.Active, cancellationToken)
            ?? throw new InvalidOperationException("The target membership plan is unavailable.");

        // Downgrades take effect at the end of the current paid period; no charge or credit is raised.
        subscription.PendingPlanId = newPlan.Id;
        subscription.PendingChangeAtUtc = subscription.CurrentPeriodEndUtc;
        subscription.UpdatedAtUtc = DateTimeOffset.UtcNow;
        AddEvent(subscription, SubscriptionEventType.Downgraded, $"Downgrade to {newPlan.Name} scheduled for the end of the current period.", null, subscription.Currency, null);
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<Subscription> CancelAsync(Guid studentId, Guid subscriptionId, bool immediate, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var subscription = await LoadOwnedAsync(studentId, subscriptionId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var wasPendingPayment = subscription.Status == SubscriptionStatus.PendingPayment;

        if (immediate)
        {
            subscription.Status = SubscriptionStatus.Cancelled;
            subscription.CancelledAtUtc = now;
            subscription.CancelAtPeriodEnd = false;
            AddEvent(subscription, SubscriptionEventType.Cancelled, "Subscription cancelled immediately.", null, subscription.Currency, actorUserId);
            await SetMembershipPointerAsync(subscription, MembershipStatus.Cancelled, cancellationToken);

            // Cancel any pending order for this subscription
            if (wasPendingPayment)
            {
                var pendingOrder = await dbContext.PaymentOrders
                    .FirstOrDefaultAsync(o => o.SubscriptionId == subscription.Id && o.Status == OrderStatus.Pending, cancellationToken);
                if (pendingOrder != null)
                {
                    pendingOrder.Status = OrderStatus.Cancelled;
                    pendingOrder.FailureReason = "Subscription cancelled";
                }
            }
        }
        else
        {
            subscription.CancelAtPeriodEnd = true;
            AddEvent(subscription, SubscriptionEventType.ScheduledForCancellation, "Subscription will end at the end of the current period.", null, subscription.Currency, actorUserId);
        }

        subscription.UpdatedAtUtc = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<Subscription> PauseAsync(Guid studentId, Guid subscriptionId, Guid? actorUserId, CancellationToken cancellationToken)
    {
        if (!_options.AllowPause) throw new InvalidOperationException("Pausing is not supported for this academy.");
        var subscription = await LoadOwnedAsync(studentId, subscriptionId, cancellationToken);
        if (subscription.Status != SubscriptionStatus.Active && subscription.Status != SubscriptionStatus.Trialing)
            throw new InvalidOperationException("Only an active subscription can be paused.");

        subscription.Status = SubscriptionStatus.Paused;
        subscription.PausedAtUtc = DateTimeOffset.UtcNow;
        subscription.UpdatedAtUtc = DateTimeOffset.UtcNow;
        AddEvent(subscription, SubscriptionEventType.Paused, "Subscription paused.", null, subscription.Currency, actorUserId);
        await SetMembershipPointerAsync(subscription, MembershipStatus.Cancelled, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<Subscription> ResumeAsync(Guid studentId, Guid subscriptionId, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var subscription = await LoadOwnedAsync(studentId, subscriptionId, cancellationToken);
        if (subscription.Status != SubscriptionStatus.Paused)
            throw new InvalidOperationException("Only a paused subscription can be resumed.");

        var now = DateTimeOffset.UtcNow;
        subscription.Status = SubscriptionStatus.Active;
        subscription.PausedAtUtc = null;
        // Resuming restarts a fresh billing period from now.
        subscription.CurrentPeriodStartUtc = now;
        subscription.CurrentPeriodEndUtc = AddInterval(now, subscription.BillingInterval);
        subscription.UpdatedAtUtc = now;
        AddEvent(subscription, SubscriptionEventType.Resumed, "Subscription resumed.", null, subscription.Currency, actorUserId);
        await SetMembershipPointerAsync(subscription, MembershipStatus.Active, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return subscription;
    }

    public async Task<SubscribeResult> ReactivateAsync(Guid studentId, Guid subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await LoadOwnedAsync(studentId, subscriptionId, cancellationToken);
        if (subscription.Status is not (SubscriptionStatus.Cancelled or SubscriptionStatus.Expired) && !subscription.CancelAtPeriodEnd)
            throw new InvalidOperationException("Only a cancelled or expired subscription can be reactivated.");

        var plan = await dbContext.MembershipPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == subscription.MembershipPlanId && p.IsActive, cancellationToken)
            ?? throw new InvalidOperationException("The previous plan is no longer available.");

        var now = DateTimeOffset.UtcNow;

        // If subscription is still active but scheduled for cancellation, just remove the flag
        if (subscription.Status == SubscriptionStatus.Active && subscription.CancelAtPeriodEnd)
        {
            subscription.CancelAtPeriodEnd = false;
            subscription.UpdatedAtUtc = now;
            AddEvent(subscription, SubscriptionEventType.Reactivated, $"Subscription reactivated on {plan.Name}.", 0m, plan.Currency, null);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new SubscribeResult(subscription, null);
        }

        var price = PriceFor(plan, subscription.BillingInterval);
        subscription.Status = SubscriptionStatus.PendingPayment;
        subscription.Price = price;
        subscription.CancelAtPeriodEnd = false;
        subscription.CancelledAtUtc = null;
        subscription.CurrentPeriodStartUtc = now;
        subscription.CurrentPeriodEndUtc = AddInterval(now, subscription.BillingInterval);
        subscription.UpdatedAtUtc = now;
        AddEvent(subscription, SubscriptionEventType.Reactivated, $"Subscription reactivated on {plan.Name}.", price, plan.Currency, null);

        var order = await CreateOrderAsync(subscription, plan, price, $"Reactivation: {plan.Name}", cancellationToken);
        var invoice = CreateInvoice(subscription, price, subscription.CurrentPeriodStartUtc, subscription.CurrentPeriodEndUtc);
        invoice.PaymentOrderId = order.Id;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SubscribeResult(subscription, order);
    }

    public async Task<PlanChangeResult> RenewAsync(Guid studentId, Guid subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await LoadOwnedAsync(studentId, subscriptionId, cancellationToken);
        if (subscription.Status is SubscriptionStatus.Cancelled or SubscriptionStatus.Expired)
            throw new InvalidOperationException("A cancelled or expired subscription must be reactivated first.");
        if (subscription.CancelAtPeriodEnd)
            throw new InvalidOperationException("This subscription is set to end and cannot be renewed.");

        var plan = subscription.Plan ?? await dbContext.MembershipPlans.AsNoTracking().FirstAsync(p => p.Id == subscription.MembershipPlanId, cancellationToken);
        var price = PriceFor(plan, subscription.BillingInterval);
        subscription.Price = price;

        var periodStart = subscription.CurrentPeriodEndUtc;
        var periodEnd = AddInterval(periodStart, subscription.BillingInterval);
        subscription.CurrentPeriodStartUtc = periodStart;
        subscription.CurrentPeriodEndUtc = periodEnd;
        subscription.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var invoice = CreateInvoice(subscription, price, periodStart, periodEnd);

        var order = await CreateOrderAsync(subscription, plan, price, $"Renewal: {plan.Name}", cancellationToken);
        invoice.PaymentOrderId = order.Id;
        AddEvent(subscription, SubscriptionEventType.Renewed, $"Renewal for {plan.Name} invoiced.", price, subscription.Currency, null);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new PlanChangeResult(subscription, order);
    }

    // ---- Payment integration (called by the payment module) ----

    // Activates or extends a subscription after a verified successful payment.
    public async Task ActivateFromOrderAsync(PaymentOrder order, CancellationToken cancellationToken)
    {
        if (order.SubscriptionId is not { } subscriptionId) return;

        var subscription = await dbContext.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId, cancellationToken);
        if (subscription is null) return;

        var now = DateTimeOffset.UtcNow;
        var plan = subscription.Plan;
        var isInitial = subscription.Status == SubscriptionStatus.PendingPayment;

        // Mark the invoice that collected this payment as paid.
        var invoices = await dbContext.SubscriptionInvoices
            .Where(i => i.SubscriptionId == subscriptionId && i.PaymentOrderId == order.Id)
            .ToListAsync(cancellationToken);
        foreach (var invoice in invoices)
        {
            invoice.Status = SubscriptionInvoiceStatus.Paid;
            invoice.PaidAtUtc = now;
            invoice.FailureReason = null;
        }

        if (isInitial)
        {
            var trialDays = plan.TrialDays > 0 ? plan.TrialDays : _options.DefaultTrialDays;
            subscription.CurrentPeriodStartUtc = now;
            if (trialDays > 0)
            {
                subscription.Status = SubscriptionStatus.Trialing;
                subscription.TrialEndsAtUtc = now.AddDays(trialDays);
                subscription.CurrentPeriodEndUtc = AddInterval(subscription.TrialEndsAtUtc.Value, subscription.BillingInterval);
                AddEvent(subscription, SubscriptionEventType.TrialStarted, $"{trialDays}-day trial started.", null, subscription.Currency, null);
            }
            else
            {
                subscription.Status = SubscriptionStatus.Active;
                subscription.CurrentPeriodEndUtc = AddInterval(now, subscription.BillingInterval);
            }
            AddEvent(subscription, SubscriptionEventType.Activated, $"{plan.Name} subscription activated.", order.TotalAmount, order.Currency, null);
        }
        else
        {
            // Renewal or plan change: extend from the current period end (or now if already lapsed).
            var baseStart = subscription.CurrentPeriodEndUtc > now ? subscription.CurrentPeriodEndUtc : now;
            subscription.CurrentPeriodStartUtc = baseStart;
            subscription.CurrentPeriodEndUtc = AddInterval(baseStart, subscription.BillingInterval);
            subscription.Status = SubscriptionStatus.Active;
            subscription.TrialEndsAtUtc = null;

            if (subscription.PendingPlanId is { } pendingPlanId)
            {
                subscription.MembershipPlanId = pendingPlanId;
                subscription.PendingPlanId = null;
                subscription.PendingChangeAtUtc = null;
                AddEvent(subscription, SubscriptionEventType.Upgraded, "Plan change applied.", null, subscription.Currency, null);
            }

            AddEvent(subscription, SubscriptionEventType.Renewed, $"{plan.Name} subscription renewed.", order.TotalAmount, order.Currency, null);
        }

        subscription.GracePeriodEndsAtUtc = null;
        subscription.FailedPaymentCount = 0;
        subscription.NextRetryAtUtc = null;
        subscription.CancelAtPeriodEnd = false;
        subscription.UpdatedAtUtc = now;

        await SetMembershipPointerAsync(subscription, MembershipStatus.Active, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // Records a failed renewal/upgrade payment and starts the grace period and retry schedule.
    public async Task RecordPaymentFailureAsync(PaymentOrder order, string? reason, CancellationToken cancellationToken)
    {
        if (order.SubscriptionId is not { } subscriptionId) return;

        var subscription = await dbContext.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == subscriptionId, cancellationToken);
        if (subscription is null) return;

        var now = DateTimeOffset.UtcNow;

        // If subscription is still pending payment, cancel the order
        if (subscription.Status == SubscriptionStatus.PendingPayment)
        {
            order.Status = OrderStatus.Cancelled;
            order.FailureReason = reason ?? "Payment failed";
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        subscription.FailedPaymentCount += 1;
        subscription.Status = SubscriptionStatus.PastDue;
        subscription.GracePeriodEndsAtUtc = now.AddDays(_options.GracePeriodDays);
        subscription.UpdatedAtUtc = now;

        var invoice = await dbContext.SubscriptionInvoices
            .Where(i => i.SubscriptionId == subscriptionId && i.PaymentOrderId == order.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (invoice is not null)
        {
            invoice.AttemptCount += 1;
            invoice.FailureReason = reason;
            invoice.NextRetryAtUtc = subscription.FailedPaymentCount < _options.MaxRetryAttempts
                ? now.AddHours(_options.RetryIntervalHours)
                : null;
            if (subscription.FailedPaymentCount >= _options.MaxRetryAttempts)
                invoice.Status = SubscriptionInvoiceStatus.Uncollectible;
        }

        AddEvent(subscription, SubscriptionEventType.PaymentFailed, reason ?? "Payment failed.", order.TotalAmount, order.Currency, null);

        var email = await dbContext.Users
            .Where(u => u.Id == subscription.StudentUserId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(email))
        {
            var body =
                $"<p>Hello,</p>" +
                $"<p>We could not process the renewal payment for your membership. Your access continues during the grace period " +
                $"until {subscription.GracePeriodEndsAtUtc:yyyy-MM-dd}.</p>" +
                $"<p>Please update your payment method to avoid interruption.</p>" +
                $"<p>— Alpha Medical Academy</p>";
            await emailSender.SendAsync(email, "Action needed: membership payment failed", body, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // ---- Background maintenance ----

    // Expires lapsed subscriptions (honouring grace) and applies scheduled downgrades.
    public async Task<int> ExpireSubscriptionsAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var expired = 0;

        var lapsed = await dbContext.Subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.PastDue || s.Status == SubscriptionStatus.Trialing)
            .ToListAsync(cancellationToken);

        foreach (var subscription in lapsed)
        {
            var trialActive = subscription.Status == SubscriptionStatus.Trialing
                && subscription.TrialEndsAtUtc is { } trialEnd && now <= trialEnd;
            if (trialActive) continue;

            var graceActive = subscription.Status == SubscriptionStatus.PastDue
                && subscription.GracePeriodEndsAtUtc is { } grace && now <= grace;
            if (graceActive) continue;

            if (now <= subscription.CurrentPeriodEndUtc) continue;

            subscription.Status = SubscriptionStatus.Expired;
            subscription.UpdatedAtUtc = now;
            AddEvent(subscription, SubscriptionEventType.Expired, "Subscription expired.", null, subscription.Currency, null);
            await SetMembershipPointerAsync(subscription, MembershipStatus.Expired, cancellationToken);
            if (notifications is not null)
            {
                await notifications.NotifyAsync(subscription.StudentUserId, NotificationCategory.SubscriptionExpiration,
                    "Your membership has expired",
                    "Your subscription has expired. Renew to keep your course access.",
                    link: "/membership", type: "SubscriptionExpiration", dedupeKey: $"sub-exp:{subscription.Id}",
                    channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
            }
            expired++;
        }

        // Apply scheduled downgrades whose change date has arrived.
        var dueChanges = await dbContext.Subscriptions
            .Where(s => s.PendingPlanId != null && s.PendingChangeAtUtc != null && s.PendingChangeAtUtc <= now)
            .ToListAsync(cancellationToken);
        foreach (var subscription in dueChanges)
        {
            if (subscription.PendingPlanId is { } planId)
            {
                subscription.MembershipPlanId = planId;
                subscription.PendingPlanId = null;
                subscription.PendingChangeAtUtc = null;
                subscription.UpdatedAtUtc = now;
                AddEvent(subscription, SubscriptionEventType.Downgraded, "Scheduled plan change applied.", null, subscription.Currency, null);
                expired++;
            }
        }

        if (expired > 0) await dbContext.SaveChangesAsync(cancellationToken);
        return expired;
    }

    // Creates renewal invoices/orders for auto-renewing subscriptions whose period has ended.
    public async Task<int> ProcessRenewalsAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var created = 0;

        var due = await dbContext.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.AutoRenew && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.PastDue)
                && s.CurrentPeriodEndUtc <= now)
            .ToListAsync(cancellationToken);

        foreach (var subscription in due)
        {
            var periodStart = subscription.CurrentPeriodEndUtc;
            var alreadyInvoiced = await dbContext.SubscriptionInvoices.AnyAsync(
                i => i.SubscriptionId == subscription.Id && i.BillingPeriodStartUtc == periodStart, cancellationToken);
            if (alreadyInvoiced) continue;

            var price = PriceFor(subscription.Plan, subscription.BillingInterval);
            var periodEnd = AddInterval(periodStart, subscription.BillingInterval);
            var invoice = CreateInvoice(subscription, price, periodStart, periodEnd);
            var order = await CreateOrderAsync(subscription, subscription.Plan, price, $"Renewal: {subscription.Plan.Name}", cancellationToken);
            invoice.PaymentOrderId = order.Id;
            AddEvent(subscription, SubscriptionEventType.Renewed, "Auto-renewal invoice created.", price, subscription.Currency, null);
            created++;
        }

        if (created > 0) await dbContext.SaveChangesAsync(cancellationToken);
        return created;
    }

    // Sends a renewal reminder for auto-renewing subscriptions whose period ends within the reminder window.
    public async Task<int> SendRenewalRemindersAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var window = now.AddDays(_options.RenewalReminderDays);
        var sent = 0;

        var due = await dbContext.Subscriptions
            .Include(s => s.Plan)
            .Where(s => (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing)
                && s.AutoRenew
                && !s.CancelAtPeriodEnd
                && s.CurrentPeriodEndUtc > now
                && s.CurrentPeriodEndUtc <= window)
            .ToListAsync(cancellationToken);

        foreach (var subscription in due)
        {
            var alreadySent = await dbContext.SubscriptionEvents.AnyAsync(
                e => e.SubscriptionId == subscription.Id
                    && e.Type == SubscriptionEventType.RenewalReminder
                    && e.CreatedAtUtc >= subscription.CurrentPeriodStartUtc,
                cancellationToken);
            if (alreadySent) continue;

            var email = await dbContext.Users
                .Where(u => u.Id == subscription.StudentUserId)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(email)) continue;

            var amount = subscription.Price.ToString("0.00");
            var body =
                $"<p>Hello,</p>" +
                $"<p>Your <strong>{subscription.Plan.Name}</strong> membership renews on " +
                $"{subscription.CurrentPeriodEndUtc:yyyy-MM-dd}.</p>" +
                $"<p>The renewal amount is {amount} {subscription.Currency}. No action is needed if you want to continue.</p>" +
                $"<p>Manage your membership at any time from your account.</p>" +
                $"<p>— Alpha Medical Academy</p>";

            await emailSender.SendAsync(email, "Your membership renews soon", body, cancellationToken);
            dbContext.SubscriptionEvents.Add(new SubscriptionEvent
            {
                Id = Guid.NewGuid(),
                SubscriptionId = subscription.Id,
                Type = SubscriptionEventType.RenewalReminder,
                Description = $"Renewal reminder sent for {subscription.Plan.Name}.",
                CreatedAtUtc = now
            });
            sent++;
        }

        if (sent > 0) await dbContext.SaveChangesAsync(cancellationToken);
        return sent;
    }

    // Re-attempts failed renewal payments whose retry time has arrived, up to the configured policy.
    public async Task<int> RetryFailedInvoicesAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var created = 0;

        var due = await dbContext.SubscriptionInvoices
            .Include(i => i.Subscription)
            .Where(i => i.Status == SubscriptionInvoiceStatus.Open
                && i.NextRetryAtUtc != null
                && i.NextRetryAtUtc <= now
                && i.AttemptCount < _options.MaxRetryAttempts)
            .ToListAsync(cancellationToken);

        foreach (var invoice in due)
        {
            var subscription = invoice.Subscription;
            if (subscription.Status != SubscriptionStatus.PastDue) continue;

            var plan = await dbContext.MembershipPlans.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == subscription.MembershipPlanId, cancellationToken)
                ?? throw new InvalidOperationException("The subscription plan is unavailable.");

            var order = await CreateOrderAsync(subscription, plan, invoice.Amount, $"Retry: {plan.Name}", cancellationToken);
            invoice.PaymentOrderId = order.Id;
            invoice.AttemptCount += 1;
            invoice.NextRetryAtUtc = invoice.AttemptCount < _options.MaxRetryAttempts
                ? now.AddHours(_options.RetryIntervalHours)
                : null;
            if (invoice.AttemptCount >= _options.MaxRetryAttempts)
                invoice.Status = SubscriptionInvoiceStatus.Uncollectible;

            AddEvent(subscription, SubscriptionEventType.PaymentFailed, $"Renewal payment retry {invoice.AttemptCount} scheduled.", invoice.Amount, invoice.Currency, null);
            created++;
        }

        if (created > 0) await dbContext.SaveChangesAsync(cancellationToken);
        return created;
    }

    // ---- Helpers ----

    private async Task<Subscription> LoadOwnedAsync(Guid studentId, Guid subscriptionId, CancellationToken cancellationToken)
        => await dbContext.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId && s.StudentUserId == studentId, cancellationToken)
            ?? throw new InvalidOperationException("Subscription not found.");

    private async Task<PaymentOrder> CreateOrderAsync(Subscription subscription, MembershipPlan plan, decimal amount, string description, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var tax = Math.Round(amount * _payment.TaxRatePercent / 100m, 2);
        var order = new PaymentOrder
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-{Guid.NewGuid():N}",
            StudentUserId = subscription.StudentUserId,
            SubscriptionId = subscription.Id,
            Status = OrderStatus.Pending,
            Currency = plan.Currency,
            SubtotalAmount = amount,
            DiscountAmount = 0m,
            TaxAmount = tax,
            TotalAmount = amount + tax,
            PaymentMethod = PaymentMethod.Wallet,
            TermsAccepted = true,
            CreatedAtUtc = now
        };
        order.Items.Add(new PaymentOrderItem
        {
            Id = Guid.NewGuid(),
            ItemType = OrderItemType.Membership,
            MembershipPlanId = plan.Id,
            Description = description,
            Quantity = 1,
            UnitPrice = amount,
            DiscountAmount = 0m,
            LineTotal = amount
        });
        dbContext.PaymentOrders.Add(order);
        return order;
    }

    private SubscriptionInvoice CreateInvoice(Subscription subscription, decimal amount, DateTimeOffset periodStart, DateTimeOffset periodEnd)
    {
        var now = DateTimeOffset.UtcNow;
        var invoice = new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            SubscriptionId = subscription.Id,
            InvoiceNumber = $"INV-{Guid.NewGuid():N}",
            Amount = amount,
            Currency = subscription.Currency,
            Status = SubscriptionInvoiceStatus.Open,
            BillingPeriodStartUtc = periodStart,
            BillingPeriodEndUtc = periodEnd,
            IssuedAtUtc = now,
            DueAtUtc = periodStart,
            CreatedAtUtc = now
        };
        dbContext.SubscriptionInvoices.Add(invoice);
        return invoice;
    }

    private void AddEvent(Subscription subscription, SubscriptionEventType type, string description, decimal? amount, string? currency, Guid? actorUserId)
        => dbContext.SubscriptionEvents.Add(new SubscriptionEvent
        {
            Id = Guid.NewGuid(),
            SubscriptionId = subscription.Id,
            Type = type,
            Description = description,
            Amount = amount,
            Currency = currency,
            ActorUserId = actorUserId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });

    private async Task SetMembershipPointerAsync(Subscription subscription, MembershipStatus status, CancellationToken cancellationToken)
    {
        var pointer = await dbContext.UserMemberships
            .FirstOrDefaultAsync(m => m.StudentUserId == subscription.StudentUserId, cancellationToken);
        if (pointer is null)
        {
            dbContext.UserMemberships.Add(new UserMembership
            {
                Id = Guid.NewGuid(),
                StudentUserId = subscription.StudentUserId,
                MembershipPlanId = subscription.MembershipPlanId,
                Status = status,
                Price = subscription.Price,
                Currency = subscription.Currency,
                StartedAtUtc = subscription.CurrentPeriodStartUtc,
                ExpiresAtUtc = subscription.CurrentPeriodEndUtc
            });
        }
        else
        {
            pointer.MembershipPlanId = subscription.MembershipPlanId;
            pointer.Status = status;
            pointer.Price = subscription.Price;
            pointer.Currency = subscription.Currency;
            pointer.ExpiresAtUtc = subscription.CurrentPeriodEndUtc;
        }
    }

    private static decimal PriceFor(MembershipPlan plan, BillingInterval interval)
        => interval == BillingInterval.Annual ? plan.YearlyPrice ?? plan.MonthlyPrice * 12m : plan.MonthlyPrice;

    private static DateTimeOffset AddInterval(DateTimeOffset start, BillingInterval interval)
        => interval == BillingInterval.Annual ? start.AddYears(1) : start.AddMonths(1);

    private static IReadOnlyList<string> ParseList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string>();
        try
        {
            var items = JsonSerializer.Deserialize<List<string>>(json);
            return items ?? (IReadOnlyList<string>)Array.Empty<string>();
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }
}

// Implemented by SubscriptionService so the payment module can grant/deny entitlements without a circular dependency.
public interface IPaymentIntegration
{
    Task ActivateFromOrderAsync(PaymentOrder order, CancellationToken cancellationToken);

    Task RecordPaymentFailureAsync(PaymentOrder order, string? reason, CancellationToken cancellationToken);
}