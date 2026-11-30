namespace AlphaMedicalAcademy.Server.Data;

public enum PaymentStatus
{
    Pending,
    Processing,
    Succeeded,
    Failed,
    Cancelled,
    Refunded,
    PartiallyRefunded
}

public enum OrderStatus
{
    Pending,
    Completed,
    Cancelled,
    Refunded,
    PartiallyRefunded
}

public enum PaymentMethod
{
    Card,
    BankTransfer,
    Manual,
    Wallet,
    Cash
}

public enum OrderItemType
{
    Course,
    Subscription,
    Membership,
    Institutional,
    Scholarship
}

public enum PaymentRefundStatus
{
    Pending,
    Succeeded,
    Failed
}

// A checkout order created from server-verified prices. Never trusts client-supplied amounts.
public sealed class PaymentOrder
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public Guid StudentUserId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public string Currency { get; set; } = "USD";

    public decimal SubtotalAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Manual;

    public string? ProviderName { get; set; }

    // Set when the order is a subscription's first period, renewal, or plan change.
    public Guid? SubscriptionId { get; set; }

    // Discount / assistance links, used for financial reporting and audit.
    public Guid? CouponId { get; set; }

    public Guid? CampaignId { get; set; }

    public Guid? ScholarshipApplicationId { get; set; }

    public bool TermsAccepted { get; set; }

    public string? FailureReason { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? PaidAtUtc { get; set; }

    public ApplicationUser Student { get; set; } = null!;

    public ICollection<PaymentOrderItem> Items { get; set; } = new List<PaymentOrderItem>();

    public ICollection<PaymentTransaction> Transactions { get; set; } = new List<PaymentTransaction>();
}

public sealed class PaymentOrderItem
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public OrderItemType ItemType { get; set; }

    public Guid? CourseId { get; set; }

    public Guid? MembershipPlanId { get; set; }

    // Set when a coupon or campaign discounted this line.
    public Guid? CouponId { get; set; }

    public Guid? CampaignId { get; set; }

    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; } = 1;

    public decimal UnitPrice { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal LineTotal { get; set; }

    public PaymentOrder Order { get; set; } = null!;
}

// One row per payment attempt. IdempotencyKey prevents duplicate charges.
public sealed class PaymentTransaction
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public string TransactionNumber { get; set; } = string.Empty;

    public string Provider { get; set; } = string.Empty;

    public string? ProviderReference { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "USD";

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public string? FailureReason { get; set; }

    public decimal RefundedAmount { get; set; }

    public PaymentRefundStatus RefundStatus { get; set; } = PaymentRefundStatus.Pending;

    // Unique per (provider, idempotency key); blocks duplicate processing.
    public string? IdempotencyKey { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public DateTimeOffset? SucceededAtUtc { get; set; }

    public PaymentOrder Order { get; set; } = null!;

    public ICollection<PaymentRefund> Refunds { get; set; } = new List<PaymentRefund>();
}

public sealed class PaymentRefund
{
    public Guid Id { get; set; }

    public Guid TransactionId { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "USD";

    public string? Reason { get; set; }

    public PaymentRefundStatus Status { get; set; } = PaymentRefundStatus.Pending;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ProcessedAtUtc { get; set; }

    public PaymentTransaction Transaction { get; set; } = null!;
}

// Stores processed webhook event ids so a redelivered webhook is applied at most once.
public sealed class PaymentWebhookEvent
{
    public Guid Id { get; set; }

    public string Provider { get; set; } = string.Empty;

    public string EventId { get; set; } = string.Empty;

    public string EventType { get; set; } = string.Empty;

    public string PayloadHash { get; set; } = string.Empty;

    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ProcessedAtUtc { get; set; }
}

public enum MembershipStatus
{
    Active,
    Cancelled,
    Expired
}

// A student's active membership/subscription, granted after a verified membership or subscription payment.
public sealed class UserMembership
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid MembershipPlanId { get; set; }

    public MembershipStatus Status { get; set; } = MembershipStatus.Active;

    public decimal Price { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public MembershipPlan Plan { get; set; } = null!;
}