namespace AlphaMedicalAcademy.Server.Data;

public sealed class InAppNotification
{
    public Guid Id { get; set; }

    public Guid RecipientUserId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string? Link { get; set; }

    public string Category { get; set; } = nameof(NotificationCategory.Other);

    public string Priority { get; set; } = "normal";

    public bool IsArchived { get; set; }

    public DateTimeOffset? ArchivedAtUtc { get; set; }

    public string? DedupeKey { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ReadAtUtc { get; set; }

    public ApplicationUser Recipient { get; set; } = null!;

    public ICollection<NotificationDeliveryJob> Deliveries { get; set; } = new List<NotificationDeliveryJob>();
}