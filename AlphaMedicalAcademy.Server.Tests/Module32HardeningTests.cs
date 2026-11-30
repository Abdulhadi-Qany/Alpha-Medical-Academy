using System.Security.Claims;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Ai;
using AlphaMedicalAcademy.Server.Services.Analytics;
using AlphaMedicalAcademy.Server.Services.Content;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class Module32HardeningTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ClaimsPrincipal PrincipalWithRole(string role)
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test");
        return new ClaimsPrincipal(identity);
    }

    private static AnalyticsController BuildAnalyticsController(ApplicationDbContext db, ClaimsPrincipal user)
    {
        var controller = new AnalyticsController(new AnalyticsService(db))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
        return controller;
    }

    // ---- Part E8: authorization tests ----

    [TestMethod]
    public async Task Analytics_AdminRole_CanListReports()
    {
        await using var db = NewContext();
        var controller = BuildAnalyticsController(db, PrincipalWithRole("Administrator"));
        var result = controller.ListReports();
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task Analytics_StudentRole_IsForbidden()
    {
        await using var db = NewContext();
        var controller = BuildAnalyticsController(db, PrincipalWithRole("Student"));
        var result = controller.ListReports();
        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public void AiController_Usage_RequiresSuperAdmin()
    {
        var endpoint = typeof(AiController).GetMethod(nameof(AiController.Usage))!;
        var attribute = endpoint.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().FirstOrDefault();
        Assert.IsNotNull(attribute);
        Assert.IsTrue(attribute!.Roles!.Contains("SuperAdministrator"));
    }

    // ---- Part C1: scheduled publication ----

    [TestMethod]
    public async Task ScheduledPublish_PublishesDueContent()
    {
        await using var db = NewContext();
        var past = DateTimeOffset.UtcNow.AddMinutes(-5);
        var future = DateTimeOffset.UtcNow.AddHours(1);
        db.ContentPages.Add(new ContentPage { Slug = "due", Title = "Due", IsPublished = false, PublishAtUtc = past });
        db.ContentPages.Add(new ContentPage { Slug = "later", Title = "Later", IsPublished = false, PublishAtUtc = future });
        db.BlogPosts.Add(new BlogPost { Slug = "post-due", Title = "Post", IsPublished = false, PublishAtUtc = past });
        db.SiteAnnouncements.Add(new SiteAnnouncement { Title = "Ann", IsPublished = false, PublishAtUtc = past });
        db.SiteAnnouncements.Add(new SiteAnnouncement { Title = "Draft", IsPublished = false, PublishAtUtc = null });
        await db.SaveChangesAsync();

        var service = new ScheduledPublishService(db, NullLogger<ScheduledPublishService>.Instance);
        var count = await service.PublishDueAsync(CancellationToken.None);

        Assert.AreEqual(3, count);
        Assert.IsTrue(await db.ContentPages.AnyAsync(p => p.Slug == "due" && p.IsPublished));
        Assert.IsFalse(await db.ContentPages.AnyAsync(p => p.Slug == "later" && p.IsPublished));
        Assert.IsTrue(await db.BlogPosts.AnyAsync(p => p.Slug == "post-due" && p.IsPublished));
        Assert.IsFalse(await db.SiteAnnouncements.AnyAsync(a => a.Title == "Draft" && a.IsPublished));
    }

    // ---- Part B2: real cost accounting ----

    [TestMethod]
    public async Task Ai_RecordsNonZeroCost()
    {
        await using var db = NewContext();
        var options = new AiOptions { Enabled = true, InputCostPer1kTokensUsd = 0.0015m, OutputCostPer1kTokensUsd = 0.006m };
        var service = new AiService(db, new HeuristicAiProvider(), Options.Create(options));
        var userId = Guid.NewGuid();

        await service.GenerateAsync(userId, AiFeatures.Quiz, "Cardiology", null, CancellationToken.None);

        var record = await db.AiUsageRecords.SingleAsync(u => u.UserId == userId);
        Assert.IsTrue(record.CostUsd > 0m, "Cost should be computed from token counts.");
    }

    [TestMethod]
    public async Task Ai_CostCap_ThrowsLimit()
    {
        await using var db = NewContext();
        var options = new AiOptions { Enabled = true, MaxCostPerDayUsd = 0m };
        var service = new AiService(db, new HeuristicAiProvider(), Options.Create(options));

        await AssertThrowsAsync<AiLimitException>(
            () => service.GenerateAsync(Guid.NewGuid(), AiFeatures.Quiz, "x", null, CancellationToken.None));
    }

    private static async Task AssertThrowsAsync<TException>(Func<Task> action) where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }
        Assert.Fail($"Expected {typeof(TException).Name} was not thrown.");
    }

    // ---- Part E8: SQL Server database integration (skipped when LocalDB unavailable) ----

    [TestMethod]
    public async Task Analytics_AgainstSqlServer_ReturnsRevenueTable()
    {
        const string connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=AlphaMedicalAcademy_Test_Module32;Integrated Security=True;TrustServerCertificate=True";
        if (!await SqlServerAvailableAsync(connectionString))
        {
            Assert.Inconclusive("SQL Server LocalDB is not available; skipping database integration test.");
        }

        await using var db = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
        await db.Database.EnsureCreatedAsync();

        var service = new AnalyticsService(db);
        var table = await service.GetAsync("revenue", new AnalyticsFilter(), CancellationToken.None);

        Assert.AreEqual("Revenue", table.Title);
        Assert.AreEqual(2, table.Columns.Count);
    }

    private static async Task<bool> SqlServerAvailableAsync(string connectionString)
    {
        try
        {
            await using var db = new ApplicationDbContext(
                new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
            return await db.Database.CanConnectAsync();
        }
        catch
        {
            return false;
        }
    }
}

internal static class NullLogger<T> where T : class
{
    public static Microsoft.Extensions.Logging.ILogger<T> Instance =>
        Microsoft.Extensions.Logging.Abstractions.NullLogger<T>.Instance;
}