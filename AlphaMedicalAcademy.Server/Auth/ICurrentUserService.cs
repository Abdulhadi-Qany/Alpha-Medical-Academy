using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Auth;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    bool TryGetUserId(out Guid userId);
    bool IsAuthenticated { get; }
}

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid? UserId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user is null) return null;
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool TryGetUserId(out Guid userId)
    {
        var id = UserId;
        if (id.HasValue) { userId = id.Value; return true; }
        userId = default;
        return false;
    }

    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;
}