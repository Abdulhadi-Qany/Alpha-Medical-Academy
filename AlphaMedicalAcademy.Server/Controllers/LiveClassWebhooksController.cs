using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using AlphaMedicalAcademy.Server.Services.Live.Providers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/webhooks/live-classes/{provider}")]
public sealed class LiveClassWebhooksController(
    ApplicationDbContext dbContext,
    LiveClassService liveClassService,
    MeetingProviderFactory providerFactory) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> HandleWebhook(
        MeetingProvider provider,
        CancellationToken cancellationToken)
    {
        var adapter = providerFactory.GetAdapter(provider);
        if (adapter is null)
            return NotFound(new ProblemDetails { Status = 404, Title = "Provider not supported." });

        if (!adapter.IsConfigured)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Provider not configured." });

        var verification = await adapter.VerifyWebhookAsync(Request, GetSigningSecret(provider), cancellationToken);
        if (!verification.IsValid)
        {
            await LogWebhookEventAsync(provider, verification.Payload ?? string.Empty, null, verification.MeetingId, false, "Invalid signature: " + verification.EventType, cancellationToken);
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid webhook signature." });
        }

        var eventId = ExtractEventId(provider, verification.Payload);
        if (await IsDuplicateEventAsync(provider, eventId, cancellationToken))
        {
            return Ok(new { received = true, duplicate = true });
        }

        await LogWebhookEventAsync(provider, verification.Payload, eventId, verification.MeetingId, true, null, cancellationToken);

        try
        {
            await ProcessWebhookEventAsync(provider, verification.EventType, verification.MeetingId, verification.Payload, cancellationToken);
            await MarkWebhookProcessedAsync(eventId, cancellationToken);
        }
        catch (Exception ex)
        {
            await LogWebhookEventAsync(provider, verification.Payload, eventId, verification.MeetingId, false, ex.Message, cancellationToken);
            throw;
        }

        return Ok(new { received = true });
    }

    private async Task ProcessWebhookEventAsync(MeetingProvider provider, string? eventType, string? meetingId, string payload, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(meetingId) || string.IsNullOrWhiteSpace(eventType))
            return;

        var liveClass = await dbContext.LiveClasses
            .FirstOrDefaultAsync(lc => lc.ProviderMeetingId == meetingId, cancellationToken);

        if (liveClass is null)
            return;

        switch (eventType?.ToLowerInvariant())
        {
            case "meeting.started":
            case "started":
                if (liveClass.Status == LiveClassStatus.Scheduled)
                {
                    liveClass.Status = LiveClassStatus.Live;
                    liveClass.StartedAtUtc = DateTimeOffset.UtcNow;
                    liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                break;

            case "meeting.ended":
            case "ended":
                if (liveClass.Status == LiveClassStatus.Live)
                {
                    liveClass.Status = LiveClassStatus.Completed;
                    liveClass.EndedAtUtc = DateTimeOffset.UtcNow;
                    liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                break;

            case "recording.completed":
            case "recording_ready":
                if (liveClass.Status == LiveClassStatus.Live || liveClass.Status == LiveClassStatus.Completed)
                {
                    liveClass.IsRecorded = true;
                    liveClass.Status = LiveClassStatus.Recording;
                    liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                break;

            case "meeting.cancelled":
            case "cancelled":
                if (liveClass.Status == LiveClassStatus.Scheduled)
                {
                    liveClass.Status = LiveClassStatus.Cancelled;
                    liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                break;
        }
    }

    private string? GetSigningSecret(MeetingProvider provider)
    {
        return provider switch
        {
            MeetingProvider.Zoom => null, // Uses ClientSecret from options
            MeetingProvider.MicrosoftTeams => null, // Uses Azure AD validation
            MeetingProvider.GoogleMeet => null, // Uses channel validation
            MeetingProvider.WebRtc => null, // No standard signing secret
            _ => null
        };
    }

    private string? ExtractEventId(MeetingProvider provider, string payload)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(payload);
            var root = doc.RootElement;

            return provider switch
            {
                MeetingProvider.Zoom => root.TryGetProperty("event_ts", out var ts) ? ts.GetInt64().ToString() : null,
                MeetingProvider.MicrosoftTeams => root.TryGetProperty("id", out var id) ? id.GetString() : null,
                MeetingProvider.GoogleMeet => root.TryGetProperty("messageId", out var mid) ? mid.GetString() : null,
                MeetingProvider.WebRtc => root.TryGetProperty("eventId", out var eid) ? eid.GetString() : null,
                _ => Guid.NewGuid().ToString()
            };
        }
        catch
        {
            return Guid.NewGuid().ToString();
        }
    }

    private async Task<bool> IsDuplicateEventAsync(MeetingProvider provider, string? eventId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(eventId)) return false;
        return await dbContext.MeetingWebhookEvents
            .AnyAsync(e => e.Provider == provider && e.EventId == eventId && e.IsProcessed, cancellationToken);
    }

    private async Task LogWebhookEventAsync(
        MeetingProvider provider,
        string payload,
        string? eventId,
        string? meetingId,
        bool isValid,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        var webhookEvent = new MeetingWebhookEvent
        {
            Id = Guid.NewGuid(),
            Provider = provider,
            EventId = eventId ?? Guid.NewGuid().ToString(),
            EventType = "webhook_received",
            MeetingId = meetingId,
            PayloadJson = payload,
            ReceivedAtUtc = DateTimeOffset.UtcNow,
            IsProcessed = isValid,
            ErrorMessage = errorMessage
        };

        dbContext.MeetingWebhookEvents.Add(webhookEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task MarkWebhookProcessedAsync(string? eventId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(eventId)) return;

        var webhookEvent = await dbContext.MeetingWebhookEvents
            .FirstOrDefaultAsync(e => e.EventId == eventId, cancellationToken);

        if (webhookEvent is not null)
        {
            webhookEvent.IsProcessed = true;
            webhookEvent.ProcessedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}