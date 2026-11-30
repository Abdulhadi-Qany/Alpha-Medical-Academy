using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using System.Reflection;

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
    public void RoleSeeder_ProvidesEveryRequiredInitialRoleAndPreservesLegacyPermissions()
    {
        var requiredRoles = new[]
        {
            "SuperAdministrator", "Administrator", "AcademicManager", "Instructor", "TeachingAssistant", "Student",
            "CourseReviewer", "FinanceOfficer", "ContentManager", "ExaminationOfficer", "CertificateManager", "CustomerSupportAgent"
        };

        CollectionAssert.AreEquivalent(requiredRoles, RoleSeeder.DefaultPermissions.Keys.ToArray());
        Assert.IsTrue(RoleSeeder.DefaultPermissions["SuperAdministrator"].Contains(PermissionCatalog.CoursesManage));
        Assert.IsTrue(RoleSeeder.DefaultPermissions["SuperAdministrator"].Contains(PermissionCatalog.UsersManage));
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
        Assert.IsTrue(actions.Length >= 7);
    }
}
