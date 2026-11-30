namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class SubscriptionOptions
{
    public const string SectionName = "Subscriptions";

    // Days of continued access after a failed renewal payment before the subscription expires.
    public int GracePeriodDays { get; set; } = 3;

    // Maximum renewal payment attempts before the subscription is marked uncollectible.
    public int MaxRetryAttempts { get; set; } = 3;

    // Hours between automatic retry attempts for a failed renewal invoice.
    public int RetryIntervalHours { get; set; } = 24;

    // Default trial length (days) when a plan does not specify one.
    public int DefaultTrialDays { get; set; }

    // Whether students may pause an active subscription.
    public bool AllowPause { get; set; } = true;

    // Whether plan changes are prorated to the remaining period.
    public bool ProrationEnabled { get; set; } = true;

    // How often the background service evaluates expirations, renewals, and retries.
    public int BackgroundIntervalMinutes { get; set; } = 15;

    // Days before the period end to send a renewal reminder email.
    public int RenewalReminderDays { get; set; } = 7;
}