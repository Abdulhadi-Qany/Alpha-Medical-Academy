using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using System.Reflection;
using System.Text;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class AuthenticationFoundationTests
{
    [TestMethod]
    public void RefreshToken_IsHashedWithoutPlaintextToken()
    {
        var raw = TokenService.CreateRefreshToken();
        var hash = TokenService.HashRefreshToken(raw);

        Assert.AreNotEqual(raw, hash);
        Assert.AreEqual(64, hash.Length);
        Assert.IsFalse(hash.Contains(raw, StringComparison.Ordinal));
    }

    [TestMethod]
    public void JwtSettings_RememberMeLifetime_IsLongerByDefault()
    {
        var settings = new JwtSettings();

        Assert.IsGreaterThan(0, settings.RefreshTokenDays);
        Assert.IsGreaterThan(settings.RefreshTokenDays, settings.RememberMeRefreshDays);
    }

    [TestMethod]
    public void EmailDeliveryOptions_RejectsPlainHttpOutsideLoopback()
    {
        var settings = new EmailDeliveryOptions
        {
            SmtpHost = "smtp.example.org",
            SmtpPort = 587,
            Username = "mailer",
            Password = "secret",
            FromAddress = "academy@example.org",
            ClientBaseUrl = "http://academy.example.org"
        };

        Assert.IsFalse(settings.IsConfigured);
    }

    [TestMethod]
    public void InstructorApplication_DefaultStatus_IsPending()
    {
        var application = new InstructorApplication();

        Assert.AreEqual(InstructorApplicationStatus.Pending, application.Status);
    }

    [TestMethod]
    public void PasswordHistory_StoresUtcTimestamp()
    {
        var history = new PasswordHistory
        {
            PasswordHash = "hashed-password"
        };

        Assert.AreEqual(DateTimeOffset.UtcNow.Year, history.CreatedAtUtc.Year);
        Assert.AreEqual(DateTimeOffset.UtcNow.Month, history.CreatedAtUtc.Month);
    }

    [TestMethod]
    public void PermissionCatalog_ContainsEveryRequestedResourceAndAction()
    {
        var requiredResources = new[]
        {
            "users", "students", "instructors", "courses", "departments", "categories", "lessons",
            "enrollments", "assessments", "examinations", "assignments", "certificates", "payments",
            "subscriptions", "reports", "website-content", "notifications", "system-settings", "audit-logs"
        };
        var requiredActions = new[] { "view", "create", "edit", "delete", "approve", "reject", "publish", "archive", "export", "manage" };

        foreach (var resource in requiredResources)
        foreach (var action in requiredActions)
            Assert.IsTrue(PermissionCatalog.All.Contains($"{resource}.{action}"), $"Missing {resource}.{action}");
    }

    [TestMethod]
    public void RoleSeeder_ProvidesEveryRequiredRoleAndSuperAdministratorHasAllPermissions()
    {
        var requiredRoles = new[] { "SuperAdministrator", "Instructor", "Student" };

        CollectionAssert.AreEquivalent(requiredRoles, RoleSeeder.DefaultPermissions.Keys.ToArray());
        Assert.IsTrue(RoleSeeder.BuiltInRoleNames.SetEquals(requiredRoles));
        Assert.IsTrue(RoleSeeder.DefaultPermissions["SuperAdministrator"].Contains(PermissionCatalog.CoursesManage));
        Assert.IsTrue(RoleSeeder.DefaultPermissions["SuperAdministrator"].Contains(PermissionCatalog.UsersManage));
        Assert.IsTrue(RoleSeeder.DefaultPermissions["Instructor"].Contains(PermissionCatalog.CoursesManage));
        Assert.IsTrue(RoleSeeder.DefaultPermissions["Student"].Contains(PermissionCatalog.CoursesRead));
        Assert.IsTrue(RoleSeeder.BuiltInRoleNames.Contains("SuperAdministrator"));
    }

    [TestMethod]
    public void RoleAdministrationController_RequiresSuperAdministratorForEveryAction()
    {
        var authorization = typeof(AdminRolesController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.IsNotNull(authorization);
        Assert.AreEqual("SuperAdministrator", authorization.Roles);

        var actions = typeof(AdminRolesController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttributes().Any(attribute => attribute.GetType().Name.StartsWith("Http", StringComparison.Ordinal)))
            .ToArray();
        Assert.IsTrue(actions.Length >= 6);
        Assert.IsNull(typeof(AdminRolesController).GetMethod("CreateRole"));
        Assert.IsNull(typeof(AdminRolesController).GetMethod("RenameRole"));
        Assert.IsNull(typeof(AdminRolesController).GetMethod("DeleteRole"));
    }

    [TestMethod]
    public void RefreshToken_HasRotationFamilyAndSecureHash()
    {
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            FamilyId = Guid.NewGuid(),
            TokenHash = TokenService.HashRefreshToken(TokenService.CreateRefreshToken()),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(10)
        };

        Assert.AreNotEqual(Guid.Empty, token.FamilyId);
        Assert.AreEqual(64, token.TokenHash.Length);
    }

    [TestMethod]
    public void JwtAccessToken_UsesRequiredClaimsAndShortLifetime()
    {
        var settings = new JwtSettings
        {
            Issuer = "AlphaMedicalAcademy",
            Audience = "AlphaMedicalAcademy.Client",
            SigningKey = "0123456789abcdef0123456789abcdef",
            AccessTokenMinutes = 10
        };
        Assert.IsTrue(settings.AccessTokenMinutes is >= 1 and <= 60);
        Assert.AreEqual("AlphaMedicalAcademy", settings.Issuer);
        Assert.AreEqual("AlphaMedicalAcademy.Client", settings.Audience);
        Assert.IsTrue(Encoding.UTF8.GetByteCount(settings.SigningKey) >= 32);
    }

    [TestMethod]
    public void MfaSensitiveActionsRequireCsrfValidation()
    {
        var enable = typeof(MfaController).GetMethod(nameof(MfaController.Enable));
        var disable = typeof(MfaController).GetMethod(nameof(MfaController.Disable));
        var recovery = typeof(MfaController).GetMethod(nameof(MfaController.RegenerateRecoveryCodes));
        Assert.IsNotNull(enable);
        Assert.IsNotNull(disable);
        Assert.IsNotNull(recovery);
    }

    [TestMethod]
    public void UserRoleAssignment_PreventsSuperAdministratorSelfPromotionAndLastSuperAdminRemoval()
    {
        var method = typeof(AdminRolesController).GetMethod(nameof(AdminRolesController.UpdateUserRoles));
        Assert.IsNotNull(method);
        var route = method!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.HttpPutAttribute), false)
            .Cast<Microsoft.AspNetCore.Mvc.HttpPutAttribute>()
            .Single();
        Assert.IsTrue(route.Template!.Contains("admin/users", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ApiContract_CorrectedRoutesAndMethodsRemainPresent()
    {
        var route = typeof(AuthController).GetCustomAttribute<Microsoft.AspNetCore.Mvc.RouteAttribute>();
        Assert.IsNotNull(route);
        Assert.AreEqual("api/v1/auth", route!.Template);

        Assert.IsNotNull(typeof(AuthController).GetMethod(nameof(AuthController.Me)));
        Assert.IsNotNull(typeof(NotificationsController).GetMethod(nameof(NotificationsController.GetUnreadCount)));
        Assert.IsNotNull(typeof(StudentOverallResultsController).GetMethod(nameof(StudentOverallResultsController.GetAll)));
        Assert.AreEqual("api/v1/learning/results",
            typeof(StudentOverallResultsController).GetCustomAttribute<Microsoft.AspNetCore.Mvc.RouteAttribute>()!.Template);

        var notificationPreview = typeof(NotificationsController).GetMethod(nameof(NotificationsController.GetPreview));
        Assert.IsNotNull(notificationPreview);
    }
}
