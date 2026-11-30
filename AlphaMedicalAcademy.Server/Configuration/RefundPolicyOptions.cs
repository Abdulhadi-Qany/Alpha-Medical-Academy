namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class RefundPolicyOptions
{
    public const string SectionName = "RefundPolicy";

    public int DefaultEligibilityDays { get; set; } = 14;
    public decimal DefaultMaxProgressPercent { get; set; } = 20m;
    public bool DefaultAllowPartial { get; set; } = true;
    public bool DefaultRequireApproval { get; set; } = true;
}