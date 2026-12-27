using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/users")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class AdminUsersController(UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<IActionResult> GetUserStats(CancellationToken cancellationToken = default)
    {
        var users = await userManager.Users.AsNoTracking().ToListAsync(cancellationToken);
        var totalUsers = users.Count;
        var lockedOut = 0;
        var emailConfirmed = 0;
        var students = 0;
        var instructors = 0;
        var admins = 0;
        foreach (var user in users)
        {
            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow) lockedOut++;
            if (user.EmailConfirmed) emailConfirmed++;
            var roles = await userManager.GetRolesAsync(user);
            if (roles.Contains("Student")) students++;
            if (roles.Contains("Instructor")) instructors++;
            if (roles.Contains("SuperAdministrator")) admins++;
        }
        Response.Headers.CacheControl = "no-store";
        return Ok(new AdminUserStatsResponse(totalUsers, students, instructors, admins, lockedOut, emailConfirmed));
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] string? search, [FromQuery] string? role,
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize
            || search is { Length: > 200 } || role is { Length: > 50 } || status is { Length: > 20 })
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid query parameters."
            });

        var query = userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(user => user.Email!.Contains(term)
                || user.FirstName.Contains(term) || user.LastName.Contains(term));
        }

        var allUsers = await query.OrderBy(user => user.LastName).ThenBy(user => user.FirstName).ThenBy(user => user.Id)
            .ToListAsync(cancellationToken);

        var filtered = new List<ApplicationUser>();
        foreach (var user in allUsers)
        {
            if (!string.IsNullOrWhiteSpace(role))
            {
                var roles = await userManager.GetRolesAsync(user);
                if (!roles.Contains(role, StringComparer.Ordinal)) continue;
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                var isLocked = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
                if (status == "locked" && !isLocked) continue;
                if (status == "active" && isLocked) continue;
                if (status == "unconfirmed" && user.EmailConfirmed) continue;
                if (status == "confirmed" && !user.EmailConfirmed) continue;
            }
            filtered.Add(user);
        }

        var totalCount = filtered.Count;
        var paged = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var responses = new List<AdminUserResponse>(paged.Count);
        foreach (var user in paged)
        {
            var roles = await userManager.GetRolesAsync(user);
            responses.Add(new AdminUserResponse(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName,
                roles.Order(StringComparer.Ordinal).ToArray(), user.EmailConfirmed,
                user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow,
                user.TwoFactorEnabled, user.CreatedAtUtc));
        }

        Response.Headers.CacheControl = "no-store";
        return Ok(new AdminUserPageResponse(responses, page, pageSize, totalCount));
    }

    public sealed record AdminUserResponse(Guid Id, string Email, string FirstName, string LastName,
        IReadOnlyCollection<string> Roles, bool EmailConfirmed, bool IsLockedOut, bool MultiFactorEnabled,
        DateTimeOffset CreatedAtUtc);

    public sealed record AdminUserPageResponse(IReadOnlyCollection<AdminUserResponse> Items,
        int Page, int PageSize, int TotalCount);

    public sealed record AdminUserStatsResponse(int TotalUsers, int Students, int Instructors, int Admins, int LockedOut, int EmailConfirmed);
}
