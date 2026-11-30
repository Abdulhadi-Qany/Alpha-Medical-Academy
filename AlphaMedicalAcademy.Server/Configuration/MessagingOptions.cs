namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    public int RetentionDays { get; set; } = 365;

    public int MaxAttachmentCount { get; set; } = 3;

    public long MaxAttachmentBytes { get; set; } = 1_500_000;

    public int EditWindowMinutes { get; set; } = 15;

    public int MaxMessagesPerMinute { get; set; } = 30;

    public int RetentionSweepHours { get; set; } = 24;
}