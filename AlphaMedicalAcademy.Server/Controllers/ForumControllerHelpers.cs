using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Services.Community;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

internal static class ForumControllerHelpers
{
    public static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub"), out userId);

    public static ForumActor BuildActor(ClaimsPrincipal principal, Guid userId)
    {
        var isModerator = principal.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.For("moderation", "manage")[0]);
        var display = $"{principal.FindFirstValue("given_name") ?? string.Empty} {principal.FindFirstValue("family_name") ?? string.Empty}".Trim();
        if (string.IsNullOrWhiteSpace(display)) display = principal.FindFirstValue("name") ?? "Community member";
        return new ForumActor(userId, isModerator, display);
    }

    public static IActionResult MapException(Exception exception)
    {
        if (exception is ForumException forum)
        {
            return new ObjectResult(new ProblemDetails { Status = forum.Status, Title = forum.Title })
            {
                StatusCode = forum.Status
            };
        }
        throw exception;
    }

    public static bool TryParseEnum<TEnum>(string? value, out TEnum result) where TEnum : struct
    {
        result = default;
        return !string.IsNullOrWhiteSpace(value) && Enum.TryParse(value.Trim(), ignoreCase: true, out result);
    }
}