using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Services.Live.Providers;

public sealed record MeetingProvisionRequest(
    string Title,
    DateTimeOffset StartUtc,
    int DurationMinutes,
    string TimeZone,
    string? HostEmail);

public sealed record MeetingProvisionResult(
    string MeetingId,
    string JoinUrl,
    string? Password);

public sealed record WebhookVerificationResult(
    bool IsValid,
    string? EventType,
    string? MeetingId,
    string? Payload);

public interface IMeetingProviderAdapter
{
    MeetingProvider Provider { get; }

    bool IsConfigured { get; }

    Task<MeetingProvisionResult?> CreateMeetingAsync(MeetingProvisionRequest request, CancellationToken cancellationToken);

    Task<WebhookVerificationResult> VerifyWebhookAsync(HttpRequest request, string? signingSecret, CancellationToken cancellationToken);
}