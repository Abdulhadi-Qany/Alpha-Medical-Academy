namespace AlphaMedicalAcademy.Server.Data;

public enum PlanStatus
{
    Draft,
    Active,
    Archived
}

public enum BillingInterval
{
    Monthly,
    Annual
}

public enum SubscriptionStatus
{
    // A subscription order has been created but the first payment has not completed.
    PendingPayment,
    Trialing,
    Active,
    // A renewal payment failed; access continues only within the grace period.
    PastDue,
    Paused,
    Cancelled,
    Expired
}

public enum SubscriptionEventType
{
    Created,
    Activated,
    Renewed,
    Upgraded,
    Downgraded,
    Cancelled,
    Paused,
    Resumed,
    Expired,
    PaymentFailed,
    PaymentRecovered,
    TrialStarted,
    TrialEnded,
    ScheduledForCancellation,
    Reactivated,
    RenewalReminder
}

public enum SubscriptionInvoiceStatus
{
    Draft,
    Open,
    Paid,
    Void,
    Uncollectible
}

// Join entity: specific courses bundled into a membership plan (null AccessLimit = all courses).
public sealed class MembershipPlanCourse
{
    public Guid Id { get; set; }

    public Guid MembershipPlanId { get; set; }

    public Guid CourseId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public MembershipPlan Plan { get; set; } = null!;

    public Course Course { get; set; } = null!;
}

// A student's subscription. The authoritative lifecycle record; UserMembership is a denormalized pointer kept in sync.
public sealed class Subscription
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid MembershipPlanId { get; set; }

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.PendingPayment;

    public BillingInterval BillingInterval { get; set; } = BillingInterval.Monthly;

    public decimal Price { get; set; }

    public string Currency { get; set; } = "USD";

    // When the current paid period ends. Access is denied after this unless a grace period applies.
    public DateTimeOffset CurrentPeriodStartUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset CurrentPeriodEndUtc { get; set; } = DateTimeOffset.UtcNow.AddMonths(1);

    public DateTimeOffset? TrialEndsAtUtc { get; set; }

    // When set, the subscription is not renewed and access ends at the period end.
    public bool CancelAtPeriodEnd { get; set; }

    public DateTimeOffset? CancelledAtUtc { get; set; }

    public DateTimeOffset? PausedAtUtc { get; set; }

    // Last moment access is still granted after a failed renewal payment.
    public DateTimeOffset? GracePeriodEndsAtUtc { get; set; }

    public bool AutoRenew { get; set; } = true;

    public int FailedPaymentCount { get; set; }

    public DateTimeOffset? NextRetryAtUtc { get; set; }

    // Scheduled plan change (downgrade) applied at the next period boundary.
    public Guid? PendingPlanId { get; set; }

    public DateTimeOffset? PendingChangeAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public MembershipPlan Plan { get; set; } = null!;

    public MembershipPlan? PendingPlan { get; set; }

    public ICollection<SubscriptionInvoice> Invoices { get; set; } = new List<SubscriptionInvoice>();

    public ICollection<SubscriptionEvent> Events { get; set; } = new List<SubscriptionEvent>();
}

// A bill for one billing period. Payment is collected through the payment module (PaymentOrder).
public sealed class SubscriptionInvoice
{
    public Guid Id { get; set; }

    public Guid SubscriptionId { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "USD";

    public SubscriptionInvoiceStatus Status { get; set; } = SubscriptionInvoiceStatus.Open;

    public DateTimeOffset BillingPeriodStartUtc { get; set; }

    public DateTimeOffset BillingPeriodEndUtc { get; set; }

    public DateTimeOffset IssuedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset DueAtUtc { get; set; }

    public DateTimeOffset? PaidAtUtc { get; set; }

    public int AttemptCount { get; set; }

    public DateTimeOffset? NextRetryAtUtc { get; set; }

    public string? FailureReason { get; set; }

    // Links the invoice to the order that collects payment (renewal / upgrade / first period).
    public Guid? PaymentOrderId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Subscription Subscription { get; set; } = null!;

    public PaymentOrder? PaymentOrder { get; set; }
}

// Append-only audit trail of everything that happened to a subscription.
public sealed class SubscriptionEvent
{
    public Guid Id { get; set; }

    public Guid SubscriptionId { get; set; }

    public SubscriptionEventType Type { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal? Amount { get; set; }

    public string? Currency { get; set; }

    public Guid? ActorUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Subscription Subscription { get; set; } = null!;
}