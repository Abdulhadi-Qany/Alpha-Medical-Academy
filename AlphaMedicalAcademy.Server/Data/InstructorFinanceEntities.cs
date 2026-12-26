namespace AlphaMedicalAcademy.Server.Data;

public enum PayoutMethodStatus
{
    Unverified,
    PendingVerification,
    Verified,
    Rejected,
    Disabled
}

public enum PayoutMethodType
{
    BankTransfer,
    PaymentService,
    Other
}

public enum FinancialLedgerEntryType
{
    Sale,
    Discount,
    Refund,
    PlatformCommission,
    ProcessingFee,
    PayoutReservation,
    PayoutCompleted,
    PayoutReleased,
    Adjustment,
    Reversal
}

public enum TaxProfileStatus
{
    Incomplete,
    Submitted,
    Approved,
    Rejected
}

public sealed class InstructorPayoutMethod
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public PayoutMethodType Type { get; set; } = PayoutMethodType.BankTransfer;
    public PayoutMethodStatus Status { get; set; } = PayoutMethodStatus.Unverified;
    public string ProviderName { get; set; } = string.Empty;
    public string AccountHolderName { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public string MaskedDestination { get; set; } = string.Empty;
    public string? ProviderDestinationToken { get; set; }
    public bool IsDefault { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
}

public sealed class InstructorFinancialLedgerEntry
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public Guid? CourseId { get; set; }
    public Guid? PaymentOrderId { get; set; }
    public Guid? PayoutId { get; set; }
    public FinancialLedgerEntryType EntryType { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Reference { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset RecordedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
    public Course? Course { get; set; }
    public PaymentOrder? PaymentOrder { get; set; }
    public InstructorPayout? Payout { get; set; }
}

public sealed class InstructorTaxProfile
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string? TaxResidency { get; set; }
    public string? TaxIdentificationMasked { get; set; }
    public TaxProfileStatus Status { get; set; } = TaxProfileStatus.Incomplete;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
}

public sealed class InstructorFinancialStatement
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public DateTimeOffset PeriodFromUtc { get; set; }
    public DateTimeOffset PeriodToUtc { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal GrossSales { get; set; }
    public decimal Discounts { get; set; }
    public decimal Refunds { get; set; }
    public decimal Fees { get; set; }
    public decimal Commission { get; set; }
    public decimal NetEarnings { get; set; }
    public decimal Payouts { get; set; }
    public decimal ClosingBalance { get; set; }
    public string Status { get; set; } = "Generated";
    public DateTimeOffset GeneratedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
}

public sealed class InstructorFinancialAuditEvent
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid? ReferenceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
}
