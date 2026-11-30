using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Auth;

public sealed class SuspiciousLoginDetector(ApplicationDbContext dbContext, IEmailSender emailSender,
    Microsoft.Extensions.Options.IOptions<EmailDeliveryOptions> emailOptions,
    ILogger<SuspiciousLoginDetector> logger)
{
    public async Task DetectAsync(ApplicationUser user, HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();
        if (string.IsNullOrWhiteSpace(ipAddress) && string.IsNullOrWhiteSpace(userAgent)) return;

        var previousSessions = await dbContext.RefreshTokens.AsNoTracking()
            .Where(token => token.UserId == user.Id && token.CreatedAtUtc < DateTimeOffset.UtcNow)
            .OrderByDescending(token => token.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);

        if (previousSessions.Count == 0) return;
        var knownIp = string.IsNullOrWhiteSpace(ipAddress) || previousSessions.Any(token => token.IpAddress == ipAddress);
        var knownDevice = string.IsNullOrWhiteSpace(userAgent) || previousSessions.Any(token => token.UserAgent == userAgent);
        if (knownIp && knownDevice) return;

        var now = DateTimeOffset.UtcNow;
        var reason = !knownIp && !knownDevice ? "new IP address and device" : !knownIp ? "new IP address" : "new device";
        var detail = $"A successful sign-in was detected from a {reason}. IP: {ipAddress ?? "unknown"}.";
        dbContext.SecurityAuditEvents.Add(new SecurityAuditEvent
        {
            Id = Guid.NewGuid(), UserId = user.Id, EventType = "SuspiciousLogin", Email = user.Email,
            IpAddress = ipAddress, UserAgent = userAgent[..Math.Min(userAgent.Length, 512)],
            Detail = detail, Succeeded = true, CreatedAtUtc = now
        });
        dbContext.InAppNotifications.Add(new InAppNotification
        {
            Id = Guid.NewGuid(), RecipientUserId = user.Id, Type = "SuspiciousLogin",
            Title = "New sign-in from an unfamiliar device",
            Message = detail + " Review your active sessions if this was not you.",
            Link = "/student/sessions", CreatedAtUtc = now
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        if (emailOptions.Value.IsConfigured)
        {
            try
            {
                await emailSender.SendAsync(user.Email ?? string.Empty, "New sign-in to Alpha Medical Academy",
                    $"<p>Hello {System.Text.Encodings.Web.HtmlEncoder.Default.Encode(user.FirstName)},</p><p>{System.Text.Encodings.Web.HtmlEncoder.Default.Encode(detail)}</p><p>If this was not you, review and revoke active sessions immediately.</p>", cancellationToken);
            }
            catch (EmailDeliveryException exception)
            {
                logger.LogWarning(exception, "Suspicious-login notification email could not be delivered for user {UserId}", user.Id);
            }
        }
    }
}
