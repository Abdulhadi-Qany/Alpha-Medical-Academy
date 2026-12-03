using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Auth;

public static class RoleSeeder
{
    private const string SeedVersionClaimType = "alpha:rbac-seed-version";
    private const string SeedVersion = "4";

    public static readonly IReadOnlyDictionary<string, string[]> DefaultPermissions =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["SuperAdministrator"] = PermissionCatalog.All.ToArray(),
            ["Administrator"] = [.. PermissionCatalog.All],
            ["AcademicManager"] = [.. PermissionCatalog.For("courses", "view", "create", "edit", "approve", "reject", "publish", "archive", "manage"),
                .. PermissionCatalog.For("departments", "view", "manage"), .. PermissionCatalog.For("categories", "view", "manage"),
                .. PermissionCatalog.For("lessons", "view", "manage"), .. PermissionCatalog.For("enrollments", "view", "manage"),
                .. PermissionCatalog.For("assessments", "view", "manage"), .. PermissionCatalog.For("examinations", "view", "manage"),
                .. PermissionCatalog.For("assignments", "view", "manage"), .. PermissionCatalog.For("reports", "view", "export"),
                .. PermissionCatalog.For("instructors", "view", "manage"), .. PermissionCatalog.For("instructor-applications", "view", "manage", "approve", "reject"),
                .. PermissionCatalog.For("earnings", "view", "manage"),
                .. PermissionCatalog.For("forums", "view", "manage"), .. PermissionCatalog.For("moderation", "view", "manage"),
                .. PermissionCatalog.For("messaging", "view", "manage"),
                PermissionCatalog.CoursesRead, PermissionCatalog.CoursesManage, PermissionCatalog.CoursesReview,
                PermissionCatalog.EnrollmentsManage, PermissionCatalog.AssessmentsManage, PermissionCatalog.ReportsRead],
            ["Instructor"] = [.. PermissionCatalog.For("courses", "view", "edit"), .. PermissionCatalog.For("lessons", "view", "manage"),
                .. PermissionCatalog.For("assessments", "view", "manage"), .. PermissionCatalog.For("assignments", "view", "manage"),
                .. PermissionCatalog.For("enrollments", "view", "manage"), .. PermissionCatalog.For("instructors", "view"),
                .. PermissionCatalog.For("instructor-applications", "view"), .. PermissionCatalog.For("earnings", "view"),
                .. PermissionCatalog.For("reports", "view"),
                .. PermissionCatalog.For("forums", "view", "create", "edit", "delete", "manage"), .. PermissionCatalog.For("moderation", "view"),
                .. PermissionCatalog.For("messaging", "view", "create"),
                PermissionCatalog.CoursesRead, PermissionCatalog.CoursesManage, PermissionCatalog.AssessmentsManage],
            ["TeachingAssistant"] = [.. PermissionCatalog.For("courses", "view"), .. PermissionCatalog.For("lessons", "view"),
                .. PermissionCatalog.For("assessments", "view", "edit"), .. PermissionCatalog.For("assignments", "view", "edit"),
                .. PermissionCatalog.For("enrollments", "view"),
                .. PermissionCatalog.For("forums", "view", "create", "edit", "delete"), .. PermissionCatalog.For("moderation", "view"),
                .. PermissionCatalog.For("messaging", "view", "create"),
                PermissionCatalog.CoursesRead],
            ["Student"] = [.. PermissionCatalog.For("courses", "view"), .. PermissionCatalog.For("lessons", "view"),
                .. PermissionCatalog.For("assignments", "view", "create"), .. PermissionCatalog.For("certificates", "view"),
                .. PermissionCatalog.For("forums", "view", "create", "edit", "delete"),
                .. PermissionCatalog.For("messaging", "view", "create"), PermissionCatalog.CoursesRead],
            ["CourseReviewer"] = [.. PermissionCatalog.For("courses", "view", "approve", "reject"),
                .. PermissionCatalog.For("lessons", "view"), .. PermissionCatalog.For("reports", "view"),
                .. PermissionCatalog.For("forums", "view"), .. PermissionCatalog.For("moderation", "view"),
                .. PermissionCatalog.For("messaging", "view"),
                PermissionCatalog.CoursesRead, PermissionCatalog.CoursesReview],
            ["FinanceOfficer"] = [.. PermissionCatalog.For("payments", "view", "edit", "manage", "export"),
                .. PermissionCatalog.For("subscriptions", "view", "manage"), .. PermissionCatalog.For("enrollments", "view"),
                .. PermissionCatalog.For("coupons", "view", "manage"), .. PermissionCatalog.For("campaigns", "view", "manage"),
                .. PermissionCatalog.For("scholarships", "view", "manage"), .. PermissionCatalog.For("institutions", "view"),
                .. PermissionCatalog.For("finance", "view", "manage", "export"),
                .. PermissionCatalog.For("earnings", "view", "manage"),
                .. PermissionCatalog.For("reports", "view", "export")],
            ["ContentManager"] = [.. PermissionCatalog.For("website-content", "view", "create", "edit", "delete", "publish", "archive", "manage"),
                .. PermissionCatalog.For("content-pages", "view", "create", "edit", "delete", "publish", "archive", "manage"),
                .. PermissionCatalog.For("courses", "view", "create", "edit", "publish", "archive"),
                .. PermissionCatalog.For("categories", "view", "manage"), .. PermissionCatalog.For("lessons", "view", "manage"),
                .. PermissionCatalog.For("forums", "view", "manage"), .. PermissionCatalog.For("moderation", "view", "manage"),
                .. PermissionCatalog.For("messaging", "view"),
                PermissionCatalog.CoursesRead],
            ["ExaminationOfficer"] = [.. PermissionCatalog.For("examinations", "view", "create", "edit", "delete", "approve", "publish", "manage"),
                .. PermissionCatalog.For("assessments", "view", "manage"), .. PermissionCatalog.For("reports", "view", "export"), PermissionCatalog.AssessmentsManage],
            ["CertificateManager"] = [.. PermissionCatalog.For("certificates", "view", "create", "edit", "delete", "approve", "export", "manage"),
                .. PermissionCatalog.For("students", "view"), .. PermissionCatalog.For("reports", "view")],
            ["CustomerSupportAgent"] = [.. PermissionCatalog.For("users", "view"), .. PermissionCatalog.For("students", "view"),
                .. PermissionCatalog.For("instructors", "view"), .. PermissionCatalog.For("enrollments", "view"),
                .. PermissionCatalog.For("payments", "view"), .. PermissionCatalog.For("notifications", "view", "manage"),
                .. PermissionCatalog.For("forums", "view"), .. PermissionCatalog.For("moderation", "view", "manage"),
                .. PermissionCatalog.For("messaging", "view", "manage"), PermissionCatalog.UsersRead]
        };

    public static IReadOnlySet<string> BuiltInRoleNames { get; } = DefaultPermissions.Keys.ToHashSet(StringComparer.Ordinal);

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var applyMigrationsAtStartup = configuration.GetValue("Foundation:ApplyMigrationsAtStartup", true);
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
            await SeedAccountAsync(userManager, "admin@test.com", "Password123!", "SuperAdministrator", "Platform", "Administrator", logger);
            await SeedAccountAsync(userManager, "student@test.com", "Password123!", "Student", "Demo", "Student", logger);
        }
    }

    private static async Task SeedAccountAsync(
        UserManager<ApplicationUser> userManager,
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
    }
}
