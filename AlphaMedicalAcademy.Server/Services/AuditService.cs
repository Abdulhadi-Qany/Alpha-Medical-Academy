using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Services;

public interface IAuditService
{
    Task RecordAsync(string action, string? entityType = null, string? entityId = null,
        string? detail = null, CancellationToken cancellationToken = default);
}

// Persists administrative actions to the global audit trail.
public sealed class AuditService(
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : IAuditService
{
    public async Task RecordAsync(string action, string? entityType = null, string? entityId = null,
        string? detail = null, CancellationToken cancellationToken = default)
    {
        var context = httpContextAccessor.HttpContext;
        var userId = context?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context?.User.FindFirstValue("sub");
        var email = context?.User.FindFirstValue(ClaimTypes.Email);

        dbContext.AuditLogs.Add(new AuditLog
        {
            ActorUserId = Guid.TryParse(userId, out var parsed) ? parsed : null,
            ActorEmail = email,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Detail = detail,
            IpAddress = context?.Connection.RemoteIpAddress?.ToString(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}