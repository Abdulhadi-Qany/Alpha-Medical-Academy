using System.ComponentModel.DataAnnotations;

namespace AlphaMedicalAcademy.Server.Data;

public enum WebhookProvider
{
    Stripe = 0,
    PayPal = 1,
    HesabPay = 2,
    Zoom = 3,
    MicrosoftTeams = 4,
    GoogleMeet = 5,
    WebRtc = 6,
    Custom = 7
}

public enum WebhookEventStatus
{
    Received = 0,
    Processing = 1,
    Processed = 2,
    Failed = 3,
    Ignored = 4
}

public sealed class WebhookEvent
{
    public Guid Id { get; set; }

    public WebhookProvider Provider { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string EventId { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public WebhookEventStatus Status { get; set; } = WebhookEventStatus.Received;

    public string? ErrorMessage { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ProcessedAtUtc { get; set; }

    public DateTimeOffset? NextRetryAtUtc { get; set; }
}

public enum BackgroundJobType
{
    NotificationDispatch = 0,
    SubscriptionRenewal = 1,
    ExamReminder = 2,
    CertificateIssuance = 3,
    ScheduledPublish = 4,
    OrphanCleanup = 5,
    MessageRetention = 6,
    PaymentReconciliation = 7,
    Custom = 8
}

public enum BackgroundJobStatus
{
    Pending = 0,
    Running = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}

public sealed class FailedJob
{
    public Guid Id { get; set; }

    public BackgroundJobType JobType { get; set; }

    public string JobId { get; set; } = string.Empty;

    public string JobName { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public string ErrorMessage { get; set; } = string.Empty;

    public string? StackTrace { get; set; }

    public int Attempts { get; set; }

    public int MaxAttempts { get; set; } = 3;

    public BackgroundJobStatus Status { get; set; } = BackgroundJobStatus.Failed;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastAttemptAtUtc { get; set; }

    public DateTimeOffset? NextRetryAtUtc { get; set; }

    public DateTimeOffset? ResolvedAtUtc { get; set; }

    public string? ResolvedByUserId { get; set; }

    public string? ResolutionNotes { get; set; }
}

public enum ContentProcessingType
{
    VideoTranscoding = 0,
    ImageOptimization = 1,
    PdfGeneration = 2,
    DocumentConversion = 3,
    ThumbnailGeneration = 4,
    SubtitleGeneration = 5,
    Custom = 6
}

public enum ContentProcessingStatus
{
    Queued = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}

public sealed class ContentProcessingFailure
{
    public Guid Id { get; set; }

    public ContentProcessingType ProcessingType { get; set; }

    public string ResourceId { get; set; } = string.Empty;

    public string ResourceType { get; set; } = string.Empty;

    public string InputPath { get; set; } = string.Empty;

    public string? OutputPath { get; set; }

    public string ErrorMessage { get; set; } = string.Empty;

    public string? StackTrace { get; set; }

    public int Attempts { get; set; }

    public int MaxAttempts { get; set; } = 3;

    public ContentProcessingStatus Status { get; set; } = ContentProcessingStatus.Failed;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastAttemptAtUtc { get; set; }

    public DateTimeOffset? NextRetryAtUtc { get; set; }

    public DateTimeOffset? ResolvedAtUtc { get; set; }

    public string? ResolvedByUserId { get; set; }

    public string? ResolutionNotes { get; set; }
}

public sealed class SystemHealthCheck
{
    public Guid Id { get; set; }

    public string CheckName { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public bool IsHealthy { get; set; }

    public string? Description { get; set; }

    public string? DetailsJson { get; set; }

    public DateTimeOffset CheckedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public TimeSpan Duration { get; set; }
}

public sealed class PlatformSetting
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsSecret { get; set; }

    public bool IsReadOnly { get; set; }

    public string? ValidationRegex { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public string? UpdatedByUserId { get; set; }
}

public enum AdminContentPageType
{
    Static = 0,
    Markdown = 1,
    Html = 2
}

public enum AdminContentPageStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2
}

public sealed class AdminContentPage
{
    public Guid Id { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? TitleFa { get; set; }

    public string? TitlePs { get; set; }

    public string Content { get; set; } = string.Empty;

    public string? ContentFa { get; set; }

    public string? ContentPs { get; set; }

    public string? Summary { get; set; }

    public string? SummaryFa { get; set; }

    public string? SummaryPs { get; set; }

    public AdminContentPageType Type { get; set; } = AdminContentPageType.Markdown;

    public AdminContentPageStatus Status { get; set; } = AdminContentPageStatus.Draft;

    public bool IsSystemPage { get; set; }

    public string? MetaDescription { get; set; }

    public string? MetaKeywords { get; set; }

    public string? CanonicalUrl { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? PublishedAtUtc { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }

    public int Version { get; set; } = 1;

    public ICollection<AdminContentPageVersion> Versions { get; set; } = new List<AdminContentPageVersion>();
}

public sealed class AdminContentPageVersion
{
    public Guid Id { get; set; }

    public Guid ContentPageId { get; set; }

    public int Version { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? TitleFa { get; set; }

    public string? TitlePs { get; set; }

    public string Content { get; set; } = string.Empty;

    public string? ContentFa { get; set; }

    public string? ContentPs { get; set; }

    public string? Summary { get; set; }

    public string? SummaryFa { get; set; }

    public string? SummaryPs { get; set; }

    public string? ChangedByUserId { get; set; }

    public string? ChangeReason { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public AdminContentPage ContentPage { get; set; } = null!;
}