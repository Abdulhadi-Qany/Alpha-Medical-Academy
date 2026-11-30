using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

public sealed record NotificationDispatch(
    Guid UserId,
    string? RecipientEmail,
    string? RecipientPhone,
    string FirstName,
    string LastName,
    NotificationCategory Category,
    string Title,
    string Message,
    string? Link,
    string? TemplateKey);

public sealed record RenderedMessage(string Subject, string BodyHtml);

public interface INotificationChannelProvider
{
    NotificationChannel Channel { get; }

    Task<string?> SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken);
}

public interface INotificationService
{
    Task<Guid?> NotifyAsync(
        Guid userId,
        NotificationCategory category,
        string title,
        string message,
        string? link = null,
        string? type = null,
        string? dedupeKey = null,
        string? emailTemplateKey = null,
        string priority = "normal",
        DateTimeOffset? scheduledForUtc = null,
        IReadOnlyList<NotificationChannel>? channels = null,
        CancellationToken cancellationToken = default);

    Task<int> DispatchPendingAsync(CancellationToken cancellationToken);
}