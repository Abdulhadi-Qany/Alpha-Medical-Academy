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

public interface IMeetingProviderAdapter
{
    MeetingProvider Provider { get; }

    bool IsConfigured { get; }

    Task<MeetingProvisionResult?> CreateMeetingAsync(MeetingProvisionRequest request, CancellationToken cancellationToken);
}