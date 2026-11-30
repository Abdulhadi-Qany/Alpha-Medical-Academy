namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

    public int MaxAttempts { get; set; } = 5;

    public int InitialRetryDelaySeconds { get; set; } = 30;

    public int MaxRetryDelaySeconds { get; set; } = 3600;

    public int DispatchBatchSize { get; set; } = 25;

    public int DispatchIntervalSeconds { get; set; } = 10;

    public int ReminderWindowHours { get; set; } = 24;

    public bool EmailEnabled { get; set; } = true;

    public bool SmsEnabled { get; set; }

    public bool WebPushEnabled { get; set; }

    public string SmsProvider { get; set; } = "log";

    public string SmsApiBaseUrl { get; set; } = string.Empty;

    public string SmsApiKey { get; set; } = string.Empty;

    public string SmsSenderId { get; set; } = "AlphaMed";

    public string WebPushProvider { get; set; } = "log";

    public string WebPushPublicKey { get; set; } = string.Empty;

    public string WebPushApiBaseUrl { get; set; } = string.Empty;

    public string WebPushApiKey { get; set; } = string.Empty;
}