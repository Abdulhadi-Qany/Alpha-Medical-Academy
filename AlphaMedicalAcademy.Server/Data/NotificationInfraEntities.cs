namespace AlphaMedicalAcademy.Server.Data;

public enum NotificationCategory
{
    Registration = 0,
    EmailVerification = 1,
    Enrollment = 2,
    CourseUpdate = 3,
    NewLesson = 4,
    AssignmentDeadline = 5,
    Grading = 6,
    ExamReminder = 7,
    Result = 8,
    Certificate = 9,
    Payment = 10,
    SubscriptionExpiration = 11,
    LiveClass = 12,
    Message = 13,
    Announcement = 14,
    Account = 15,
    Other = 16
}

public enum NotificationChannel
{
    InApp = 0,
    Email = 1,
    Sms = 2,
    WebPush = 3
}

public enum NotificationDeliveryStatus
{
    Pending = 0,
    Processing = 1,
    Sent = 2,
    Failed = 3,
    Suppressed = 4
}

public sealed class NotificationDeliveryJob
{
    public Guid Id { get; set; }

    public Guid NotificationId { get; set; }

    public NotificationChannel Channel { get; set; }

    public NotificationDeliveryStatus Status { get; set; } = NotificationDeliveryStatus.Pending;

    public int Attempts { get; set; }

    public int MaxAttempts { get; set; } = 5;

    public DateTimeOffset NextAttemptAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public string? LastError { get; set; }

    public string? ProviderMessageId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? SentAtUtc { get; set; }

    public InAppNotification Notification { get; set; } = null!;
}

public sealed class NotificationPreference
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public NotificationCategory Category { get; set; }

    public bool InApp { get; set; } = true;

    public bool Email { get; set; } = true;

    public bool Sms { get; set; }

    public bool WebPush { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class EmailTemplate
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string BodyHtml { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}