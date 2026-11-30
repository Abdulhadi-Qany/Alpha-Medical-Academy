using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using System.Text.RegularExpressions;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/roles")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class AdminRolesController(
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await roleManager.Roles.OrderBy(role => role.Name).ToListAsync(cancellationToken);
        var result = new List<RoleResponse>(roles.Count);
        foreach (var role in roles)
        {
            var permissions = (await roleManager.GetClaimsAsync(role))
                .Where(claim => claim.Type == PermissionCatalog.ClaimType)
                .Select(claim => claim.Value)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray();
            var userCount = await dbContext.UserRoles.CountAsync(userRole => userRole.RoleId == role.Id, cancellationToken);
            result.Add(new RoleResponse(role.Id, role.Name ?? string.Empty, permissions,
                RoleSeeder.BuiltInRoleNames.Contains(role.Name ?? string.Empty), userCount));
        }

        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpGet("permissions")]
    public IActionResult GetPermissions() => Ok(PermissionCatalog.Groups);

    [HttpPost]
    public async Task<IActionResult> CreateRole(CreateRoleRequest request)
    {
        var roleName = request.Name.Trim();
        if (!IsValidRoleName(roleName))
        {
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                [nameof(request.Name)] = ["Use 3–50 letters, numbers, hyphens, or underscores; the name must start with a letter."]
            }) { Status = StatusCodes.Status400BadRequest });
        }

        if (await roleManager.RoleExistsAsync(roleName))
        {
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A role with that name already exists." });
        }

        var requested = request.Permissions.ToHashSet(StringComparer.Ordinal);
        var unknown = requested.Except(PermissionCatalog.All, StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The request contains unrecognized permissions.", Detail = string.Join(", ", unknown) });
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var role = new IdentityRole<Guid>(roleName);
        var createResult = await roleManager.CreateAsync(role);
        if (!createResult.Succeeded) return IdentityFailure(createResult.Errors);

        foreach (var permission in requested)
        {
            var claimResult = await roleManager.AddClaimAsync(role, new Claim(PermissionCatalog.ClaimType, permission));
            if (!claimResult.Succeeded) return IdentityFailure(claimResult.Errors);
        }

        await transaction.CommitAsync();
        return CreatedAtAction(nameof(GetRoles), new RoleResponse(role.Id, roleName,
            requested.Order(StringComparer.Ordinal).ToArray(), false, 0));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> RenameRole(Guid id, RenameRoleRequest request)
    {
        var role = await roleManager.FindByIdAsync(id.ToString());
        if (role is null) return NotFound();
        if (RoleSeeder.BuiltInRoleNames.Contains(role.Name ?? string.Empty))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Built-in roles cannot be renamed." });

        var roleName = request.Name.Trim();
        if (!IsValidRoleName(roleName))
        {
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                [nameof(request.Name)] = ["Use 3–50 letters, numbers, hyphens, or underscores; the name must start with a letter."]
            }) { Status = StatusCodes.Status400BadRequest });
        }
        var existing = await roleManager.FindByNameAsync(roleName);
        if (existing is not null && existing.Id != role.Id)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A role with that name already exists." });

        role.Name = roleName;
        var result = await roleManager.UpdateAsync(role);
        if (!result.Succeeded) return IdentityFailure(result.Errors);
        var permissions = (await roleManager.GetClaimsAsync(role))
            .Where(claim => claim.Type == PermissionCatalog.ClaimType).Select(claim => claim.Value)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return Ok(new RoleResponse(role.Id, roleName, permissions, false,
            await dbContext.UserRoles.CountAsync(userRole => userRole.RoleId == role.Id)));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(id.ToString());
        if (role is null) return NotFound();
        if (RoleSeeder.BuiltInRoleNames.Contains(role.Name ?? string.Empty))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Built-in roles cannot be deleted." });

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await dbContext.UserRoles.AnyAsync(userRole => userRole.RoleId == role.Id, cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A role assigned to users cannot be deleted. Reassign its users first." });

        var result = await roleManager.DeleteAsync(role);
        if (!result.Succeeded) return IdentityFailure(result.Errors);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/users")]
    public async Task<IActionResult> GetRoleUsers(Guid id, [FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(id.ToString());
        if (role is null) return NotFound();
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize || search is { Length: > 200 })
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Page must be positive, pageSize must be between 1 and 100, and search must not exceed 200 characters." });

        var assignedUserIds = dbContext.UserRoles.Where(userRole => userRole.RoleId == id).Select(userRole => userRole.UserId);
        var usersQuery = userManager.Users.AsNoTracking().Where(user => assignedUserIds.Contains(user.Id));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            usersQuery = usersQuery.Where(user => user.Email!.Contains(term)
                || user.FirstName.Contains(term) || user.LastName.Contains(term));
        }

        var totalCount = await usersQuery.CountAsync(cancellationToken);
        var users = await usersQuery.OrderBy(user => user.LastName).ThenBy(user => user.FirstName).ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).Select(user => new RoleUserResponse(
                user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, user.EmailConfirmed))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new RoleUserPageResponse(users, page, pageSize, totalCount));
    }

    [HttpPut("~/api/v1/admin/users/{userId:guid}/roles")]
    public async Task<IActionResult> UpdateUserRoles(Guid userId, UpdateUserRolesRequest request, CancellationToken cancellationToken)
    {
        var requested = request.Roles.ToHashSet(StringComparer.Ordinal);
        var availableRoles = (await roleManager.Roles.Select(role => role.Name).ToListAsync(cancellationToken))
            .Where(name => name is not null).Select(name => name!).ToHashSet(StringComparer.Ordinal);
        var unknown = requested.Except(availableRoles, StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The request contains unrecognized roles.", Detail = string.Join(", ", unknown) });

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var current = await userManager.GetRolesAsync(user);
        if (current.Contains("SuperAdministrator", StringComparer.Ordinal) && !requested.Contains("SuperAdministrator")
            && (await userManager.GetUsersInRoleAsync("SuperAdministrator")).Count <= 1)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "The last SuperAdministrator cannot be removed." });

        var rolesToRemove = current.Except(requested, StringComparer.Ordinal).ToArray();
        if (rolesToRemove.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded) return IdentityFailure(removeResult.Errors);
        }

        var rolesToAdd = requested.Except(current, StringComparer.Ordinal).ToArray();
        if (rolesToAdd.Length > 0)
        {
            var addResult = await userManager.AddToRolesAsync(user, rolesToAdd);
            if (!addResult.Succeeded) return IdentityFailure(addResult.Errors);
        }

        await transaction.CommitAsync(cancellationToken);
        return Ok(new UserRolesResponse(user.Id, user.Email ?? string.Empty, requested.Order(StringComparer.Ordinal).ToArray()));
    }

    [HttpPut("{id:guid}/permissions")]
    public async Task<IActionResult> UpdatePermissions(Guid id, UpdatePermissionsRequest request, CancellationToken cancellationToken)
    {
        var requested = request.Permissions.ToHashSet(StringComparer.Ordinal);
        var unknown = requested.Except(PermissionCatalog.All, StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The request contains unrecognized permissions.", Detail = string.Join(", ", unknown) });

        var role = await roleManager.FindByIdAsync(id.ToString());
        if (role is null) return NotFound();
        if (string.Equals(role.Name, "SuperAdministrator", StringComparison.Ordinal))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "SuperAdministrator permissions are protected and cannot be changed here." });

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var previousClaims = (await roleManager.GetClaimsAsync(role)).Where(claim => claim.Type == PermissionCatalog.ClaimType).ToArray();
        foreach (var claim in previousClaims)
        {
            var removeResult = await roleManager.RemoveClaimAsync(role, claim);
            if (!removeResult.Succeeded) return IdentityFailure(removeResult.Errors);
        }
        foreach (var permission in requested)
        {
            var addResult = await roleManager.AddClaimAsync(role, new Claim(PermissionCatalog.ClaimType, permission));
            if (!addResult.Succeeded) return IdentityFailure(addResult.Errors);
        }

        await transaction.CommitAsync(cancellationToken);
        return Ok(new RoleResponse(role.Id, role.Name ?? string.Empty, requested.Order(StringComparer.Ordinal).ToArray(),
            RoleSeeder.BuiltInRoleNames.Contains(role.Name ?? string.Empty),
            await dbContext.UserRoles.CountAsync(userRole => userRole.RoleId == role.Id, cancellationToken)));
    }

    private static bool IsValidRoleName(string value) =>
        value.Length is >= 3 and <= 50 && Regex.IsMatch(value, "^[A-Za-z][A-Za-z0-9_-]*$", RegexOptions.CultureInvariant);

    private ObjectResult IdentityFailure(IEnumerable<IdentityError> errors) =>
        Problem(statusCode: StatusCodes.Status500InternalServerError,
            title: "The role could not be updated.", detail: string.Join("; ", errors.Select(error => error.Description)));

    public sealed record CreateRoleRequest([Required, StringLength(50, MinimumLength = 3)] string Name,
        [Required] IReadOnlyCollection<string> Permissions);
    public sealed record RenameRoleRequest([Required, StringLength(50, MinimumLength = 3)] string Name);
    public sealed record UpdatePermissionsRequest([Required] IReadOnlyCollection<string> Permissions);
    public sealed record UpdateUserRolesRequest([Required] IReadOnlyCollection<string> Roles);
    public sealed record UserRolesResponse(Guid Id, string Email, IReadOnlyCollection<string> Roles);
    public sealed record RoleResponse(Guid Id, string Name, IReadOnlyCollection<string> Permissions, bool IsBuiltIn, int UserCount);
    public sealed record RoleUserResponse(Guid Id, string Email, string FirstName, string LastName, bool EmailConfirmed);
    public sealed record RoleUserPageResponse(IReadOnlyCollection<RoleUserResponse> Items, int Page, int PageSize, int TotalCount);
}
