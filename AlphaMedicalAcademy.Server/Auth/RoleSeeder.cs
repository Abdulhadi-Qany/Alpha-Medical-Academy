using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Auth;

public static class RoleSeeder
{
    private const string SeedVersionClaimType = "alpha:rbac-seed-version";
    private const string SeedVersion = "7";

    public static readonly IReadOnlyDictionary<string, string[]> DefaultPermissions =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["SuperAdministrator"] = PermissionCatalog.All.ToArray(),
            ["Instructor"] = [.. PermissionCatalog.For("courses", "view", "create", "edit"), .. PermissionCatalog.For("lessons", "view", "manage"),
                .. PermissionCatalog.For("assessments", "view", "manage"), .. PermissionCatalog.For("assignments", "view", "manage"),
                .. PermissionCatalog.For("enrollments", "view", "manage"), .. PermissionCatalog.For("instructors", "view", "manage"),
                .. PermissionCatalog.For("instructor-applications", "view"), .. PermissionCatalog.For("earnings", "view"),
                .. PermissionCatalog.For("reports", "view"),
                .. PermissionCatalog.For("forums", "view", "create", "edit", "delete", "manage"), .. PermissionCatalog.For("moderation", "view"),
                .. PermissionCatalog.For("messaging", "view", "create"),
                PermissionCatalog.CoursesRead, PermissionCatalog.CoursesManage, PermissionCatalog.AssessmentsManage],
            ["Student"] = [.. PermissionCatalog.For("courses", "view"), .. PermissionCatalog.For("lessons", "view"),
                .. PermissionCatalog.For("assignments", "view", "create"), .. PermissionCatalog.For("certificates", "view"),
                .. PermissionCatalog.For("forums", "view", "create", "edit", "delete"),
                .. PermissionCatalog.For("messaging", "view", "create"), PermissionCatalog.CoursesRead]
        };

    public static IReadOnlySet<string> BuiltInRoleNames { get; } = DefaultPermissions.Keys.ToHashSet(StringComparer.Ordinal);

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var applyMigrationsAtStartup = configuration.GetValue("Foundation:ApplyMigrationsAtStartup", false);
        if (applyMigrationsAtStartup)
        {
            await context.Database.MigrateAsync();
        }

        foreach (var (roleName, permissions) in DefaultPermissions)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Could not create the {roleName} role: {string.Join("; ", result.Errors.Select(error => error.Description))}");
                }

                role = await roleManager.FindByNameAsync(roleName)
                    ?? throw new InvalidOperationException($"The {roleName} role was created but could not be loaded.");
            }

            var roleClaims = await roleManager.GetClaimsAsync(role);
            var hasCurrentSeedVersion = roleClaims.Any(claim => claim.Type == SeedVersionClaimType && claim.Value == SeedVersion);
            if (!hasCurrentSeedVersion)
            {
                var existingPermissions = roleClaims
                    .Where(claim => claim.Type == PermissionCatalog.ClaimType)
                    .Select(claim => claim.Value)
                    .ToHashSet(StringComparer.Ordinal);
                foreach (var permission in permissions.Except(existingPermissions, StringComparer.Ordinal))
                {
                    var result = await roleManager.AddClaimAsync(role, new Claim(PermissionCatalog.ClaimType, permission));
                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException($"Could not assign {permission} to {roleName}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
                    }
                }

                var markerResult = await roleManager.AddClaimAsync(role, new Claim(SeedVersionClaimType, SeedVersion));
                if (!markerResult.Succeeded)
                {
                    throw new InvalidOperationException($"Could not mark the {roleName} role as initialized: {string.Join("; ", markerResult.Errors.Select(error => error.Description))}");
                }
            }
        }

        var staleRoles = (await roleManager.Roles.ToListAsync())
            .Where(role => !BuiltInRoleNames.Contains(role.Name ?? string.Empty))
            .ToList();
        foreach (var role in staleRoles)
        {
            var roleName = role.Name ?? string.Empty;
            foreach (var member in await userManager.GetUsersInRoleAsync(roleName))
            {
                await userManager.RemoveFromRoleAsync(member, roleName);
            }

            foreach (var claim in await roleManager.GetClaimsAsync(role))
            {
                await roleManager.RemoveClaimAsync(role, claim);
            }

            await roleManager.DeleteAsync(role);
            logger.LogInformation("Removed unsupported role {RoleName}", roleName);
        }

        var email = configuration["Bootstrap:SuperAdministrator:Email"];
        var password = configuration["Bootstrap:SuperAdministrator:Password"];
        if (string.IsNullOrWhiteSpace(email) != string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Configure both Bootstrap:SuperAdministrator:Email and Password, or neither.");
        }

        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = "Platform",
                    LastName = "Administrator"
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Could not create the configured initial administrator: {string.Join("; ", result.Errors.Select(error => error.Description))}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, "SuperAdministrator"))
            {
                var result = await userManager.AddToRoleAsync(user, "SuperAdministrator");
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Could not grant the configured user SuperAdministrator: {string.Join("; ", result.Errors.Select(error => error.Description))}");
                }
            }
        }
        else
        {
            logger.LogWarning("No initial SuperAdministrator is configured. Set Bootstrap:SuperAdministrator secrets before production use.");
        }

        if (configuration.GetValue("Bootstrap:SeedAccounts", false))
        {
            var hostEnv = services.GetService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
            if (hostEnv is not null && hostEnv.IsProduction())
            {
                throw new InvalidOperationException("Bootstrap:SeedAccounts must not be enabled in production environment; refusing to seed demo accounts.");
            }
            await SeedAccountAsync(userManager, context, "admin@test.com", "Password123!", "SuperAdministrator", "Platform", "Administrator", logger);
            await SeedAccountAsync(userManager, context, "instructor@test.com", "Password123!", "Instructor", "Demo", "Instructor", logger);
            await SeedAccountAsync(userManager, context, "student@test.com", "Password123!", "Student", "Demo", "Student", logger);
        }
    }

    private static async Task SeedAccountAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext dbContext,
        string email,
        string password,
        string role,
        string firstName,
        string lastName,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };
            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                logger.LogError("Could not seed account {Email}: {Errors}", email, string.Join("; ", created.Errors.Select(error => error.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var added = await userManager.AddToRoleAsync(user, role);
            if (!added.Succeeded)
            {
                logger.LogError("Could not assign {Role} to {Email}: {Errors}", role, email, string.Join("; ", added.Errors.Select(error => error.Description)));
            }
        }

        if (role == "Instructor")
        {
            var existingProfile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(ip => ip.UserId == user.Id);
            if (existingProfile is null)
            {
                var profile = new InstructorProfile
                {
                    UserId = user.Id,
                    Name = $"{firstName} {lastName}",
                    Slug = email.Split('@')[0].ToLowerInvariant(),
                    Headline = $"{role} at Alpha Medical Academy",
                    Bio = $"Demo {role} account for development and testing.",
                    Department = "General",
                    Status = InstructorStatus.Active,
                    IsPublished = true,
                    AcceptsStudents = true,
                    SortOrder = 0,
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };
                dbContext.InstructorProfiles.Add(profile);
                await dbContext.SaveChangesAsync();
                logger.LogInformation("Created InstructorProfile for seeded instructor {Email}", email);
            }
        }
    }
}
