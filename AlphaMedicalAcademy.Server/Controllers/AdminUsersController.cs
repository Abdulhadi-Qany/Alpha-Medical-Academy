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
    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize
            || search is { Length: > 200 })
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Page must be positive, pageSize must be between 1 and 100, and search must not exceed 200 characters."
            });

        var query = userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(user => user.Email!.Contains(term)
                || user.FirstName.Contains(term) || user.LastName.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var users = await query.OrderBy(user => user.LastName).ThenBy(user => user.FirstName).ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var responses = new List<AdminUserResponse>(users.Count);
        foreach (var user in users)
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
}
