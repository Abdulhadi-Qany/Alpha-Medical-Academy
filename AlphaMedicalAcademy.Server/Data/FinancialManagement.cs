namespace AlphaMedicalAcademy.Server.Data;

public enum InvoiceStatus
{
    Draft,
    Issued,
    Paid,
    PartiallyPaid,
    Overdue,
    Cancelled,
    Refunded,
    PartiallyRefunded
}

public enum RefundStatus
{
    Requested,
    UnderReview,
    Approved,
    Rejected,
    Processed,
    Failed
}

public enum RefundType
{
    Full,
    Partial
}

public enum RefundReason
{
    CourseNotStarted,
    Dissatisfaction,
    TechnicalIssue,
    DuplicatePayment,
    CourseCancelled,
    ScholarshipAdjustment,
    InstitutionalAdjustment,
    Other
}

public sealed class Invoice
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid StudentUserId { get; set; }
    public ApplicationUser? Student { get; set; }
    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }
    public DateTimeOffset InvoiceDateUtc { get; set; }
    public DateTimeOffset? DueDateUtc { get; set; }
    public InvoiceStatus Status { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public string? PaymentReference { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public List<InvoiceLine> Lines { get; set; } = new();
    public List<Refund> Refunds { get; set; } = new();
}

public sealed class InvoiceLine
{
    public Guid Id { get; set; }
    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public OrderItemType ItemType { get; set; }
    public Guid? CourseId { get; set; }
    public Course? Course { get; set; }
    public Guid? MembershipPlanId { get; set; }
    public MembershipPlan? MembershipPlan { get; set; }
    public Guid? SubscriptionId { get; set; }
    public Subscription? Subscription { get; set; }
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }
    public int SortOrder { get; set; }
}

public sealed class Refund
{
    public Guid Id { get; set; }
    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public Guid RequestedByUserId { get; set; }
    public ApplicationUser? RequestedBy { get; set; }
    public RefundStatus Status { get; set; }
    public RefundType Type { get; set; }
    public RefundReason Reason { get; set; }
    public string? ReasonNotes { get; set; }
    public string? SupportingDocumentsJson { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public Guid? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTimeOffset RequestedAtUtc { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public string? PaymentReference { get; set; }
    public List<RefundLine> Lines { get; set; } = new();
}

public sealed class RefundLine
{
    public Guid Id { get; set; }
    public Guid RefundId { get; set; }
    public Refund? Refund { get; set; }
    public Guid InvoiceLineId { get; set; }
    public InvoiceLine? InvoiceLine { get; set; }
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
}

public sealed class RefundPolicy
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int EligibilityDays { get; set; } = 14;
    public decimal MaxProgressPercent { get; set; } = 20m;
    public bool AllowPartialRefund { get; set; } = true;
    public bool RequireApproval { get; set; } = true;
    public List<RefundReason> AllowedReasons { get; set; } = Enum.GetValues<RefundReason>().ToList();
    public List<Guid> ApplicableCourseIds { get; set; } = new();
    public List<Guid> ApplicablePlanIds { get; set; } = new();
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

public sealed class FinancialSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DefaultCurrency { get; set; } = "USD";
    public decimal TaxRatePercent { get; set; }
    public string InvoiceNumberPrefix { get; set; } = "INV";
    public int InvoiceNumberLength { get; set; } = 8;
    public int InvoiceDueDays { get; set; } = 30;
    public bool AutoGenerateReceipts { get; set; } = true;
    public string CompanyName { get; set; } = "Alpha Medical Academy";
    public string CompanyAddress { get; set; } = string.Empty;
    public string CompanyTaxId { get; set; } = string.Empty;
    public string ReceiptFooterText { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; set; }
}