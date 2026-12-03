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

    private static ClaimsPrincipal PrincipalWithUserId(Guid userId)
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test");
        return new ClaimsPrincipal(identity);
    }

    private static ClaimsPrincipal PrincipalWithRoleAndUserId(string role, Guid userId)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, role), new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "test");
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

    private static AiController BuildAiController(ApplicationDbContext db, ClaimsPrincipal user, IAiService aiService)
    {
        var controller = new AiController(aiService, new CourseQaService(db), db)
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
    public async Task Analytics_Anonymous_IsForbidden()
    {
        await using var db = NewContext();
        var controller = BuildAnalyticsController(db, new ClaimsPrincipal());
        var result = controller.ListReports();
        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task Analytics_FinanceOfficer_CanAccessFinancialReports()
    {
        await using var db = NewContext();
        var controller = BuildAnalyticsController(db, PrincipalWithRole("FinanceOfficer"));
        var result = controller.ListReports();
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task Analytics_AcademicManager_CanAccessAnalytics()
    {
        await using var db = NewContext();
        var controller = BuildAnalyticsController(db, PrincipalWithRole("AcademicManager"));
        var result = controller.ListReports();
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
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

    [TestMethod]
    public void AiController_ClassLevelAuthorizePresent()
    {
        var classAttributes = typeof(AiController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true);
        Assert.IsTrue(classAttributes.Length > 0, "AiController should have class-level [Authorize] attribute");
    }

    [TestMethod]
    public async Task AiController_Availability_ReturnsFeaturesForAuthenticatedUser()
    {
        await using var db = NewContext();
        var userId = Guid.NewGuid();
        var aiService = new AiService(db, new HeuristicAiProvider(), Options.Create(new AiOptions { Enabled = true }));
        var controller = BuildAiController(db, PrincipalWithUserId(userId), aiService);

        var result = await controller.Availability(CancellationToken.None);
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task AiController_Generate_WithDisabledFeature_Returns503()
    {
        await using var db = NewContext();
        var userId = Guid.NewGuid();
        var aiService = new AiService(db, new HeuristicAiProvider(), Options.Create(new AiOptions { Enabled = true, QuizGeneration = false }));
        var controller = BuildAiController(db, PrincipalWithUserId(userId), aiService);

        var result = await controller.Generate("quiz", new AiController.AiPromptRequest("test", null), CancellationToken.None);
        Assert.IsInstanceOfType(result, typeof(ObjectResult));
        var objectResult = (ObjectResult)result;
        Assert.AreEqual(503, objectResult.StatusCode);
    }

    [TestMethod]
    public async Task AiController_Generate_WithRateLimit_Returns429()
    {
        await using var db = NewContext();
        var userId = Guid.NewGuid();
        var aiService = new AiService(db, new HeuristicAiProvider(), Options.Create(new AiOptions { Enabled = true, MaxRequestsPerUserPerDay = 0 }));
        var controller = BuildAiController(db, PrincipalWithUserId(userId), aiService);

        var result = await controller.Generate("quiz", new AiController.AiPromptRequest("test", null), CancellationToken.None);
        Assert.IsInstanceOfType(result, typeof(ObjectResult));
        var objectResult = (ObjectResult)result;
        Assert.AreEqual(429, objectResult.StatusCode);
    }

    [TestMethod]
    public async Task AiController_CourseQa_ReturnsResultsForEnrolledStudent()
    {
        await using var db = NewContext();
        var courseId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        db.Courses.Add(new Course
        {
            Id = courseId,
            Title = "Test Course",
            Status = CourseStatus.Published,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        db.CourseSections.Add(new CourseSection
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            Title = "Section 1",
            Position = 1
        });
        var sectionId = db.CourseSections.Local.First().Id;
        db.CourseLessons.Add(new CourseLesson
        {
            Id = Guid.NewGuid(),
            SectionId = sectionId,
            Title = "Cardiology Basics",
            Content = "The heart has four chambers.",
            Position = 1
        });
        db.Enrollments.Add(new Enrollment
        {
            Id = Guid.NewGuid(),
            StudentUserId = userId,
            CourseId = courseId,
            Status = EnrollmentStatus.Active,
            EnrolledAtUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var aiService = new AiService(db, new HeuristicAiProvider(), Options.Create(new AiOptions { Enabled = true, CourseQA = true }));
        var controller = BuildAiController(db, PrincipalWithUserId(userId), aiService);

        var result = await controller.CourseQa(new AiController.CourseQaRequest("How many chambers does the heart have?", 5), CancellationToken.None) as OkObjectResult;
        Assert.IsNotNull(result);
        var response = result!.Value!;
        var answer = response.GetType().GetProperty("answer")!.GetValue(response) as string;
        Assert.IsNotNull(answer);
        Assert.IsFalse(string.IsNullOrWhiteSpace(answer));
        var sources = response.GetType().GetProperty("sources")!.GetValue(response) as System.Collections.IEnumerable;
        Assert.IsNotNull(sources);
    }

    [TestMethod]
    public async Task AiController_CourseQa_ReturnsNoEnrollmentMessage_WhenNotEnrolled()
    {
        await using var db = NewContext();
        var userId = Guid.NewGuid();

        var aiService = new AiService(db, new HeuristicAiProvider(), Options.Create(new AiOptions { Enabled = true, CourseQA = true }));
        var controller = BuildAiController(db, PrincipalWithUserId(userId), aiService);

        var result = await controller.CourseQa(new AiController.CourseQaRequest("Any question?", 5), CancellationToken.None) as OkObjectResult;
        Assert.IsNotNull(result);
        var response = result!.Value!;
        var answer = response.GetType().GetProperty("answer")!.GetValue(response) as string;
        Assert.IsTrue(answer!.Contains("not enrolled", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void AiController_AdminUsage_HasSuperAdminAuthorizeAttribute()
    {
        var endpoint = typeof(AiController).GetMethod(nameof(AiController.Usage))!;
        var attribute = endpoint.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().FirstOrDefault();
        Assert.IsNotNull(attribute);
        Assert.IsTrue(attribute!.Roles!.Contains("SuperAdministrator"));
    }

    [TestMethod]
    public void AiController_UpdateAvailability_HasSuperAdminAuthorizeAttribute()
    {
        var endpoint = typeof(AiController).GetMethod(nameof(AiController.UpdateAvailability))!;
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

    [TestMethod]
    public async Task Ai_UsageRecord_CapturesAllFields()
    {
        await using var db = NewContext();
        var options = new AiOptions { Enabled = true };
        var service = new AiService(db, new HeuristicAiProvider(), Options.Create(options));
        var userId = Guid.NewGuid();

        await service.GenerateAsync(userId, AiFeatures.Quiz, "Test prompt", "Test context", CancellationToken.None);

        var record = await db.AiUsageRecords.SingleAsync(u => u.UserId == userId);
        Assert.AreEqual(userId, record.UserId);
        Assert.AreEqual("quiz", record.Feature);
        Assert.AreEqual("heuristic", record.Provider);
        Assert.IsTrue(record.TokensIn > 0);
        Assert.IsTrue(record.TokensOut > 0);
        Assert.IsTrue(record.CostUsd >= 0);
        Assert.IsTrue(record.Succeeded);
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

    [TestMethod]
    public async Task Ai_AgainstSqlServer_RecordsUsage()
    {
        const string connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=AlphaMedicalAcademy_Test_Module32_Ai;Integrated Security=True;TrustServerCertificate=True";
        if (!await SqlServerAvailableAsync(connectionString))
        {
            Assert.Inconclusive("SQL Server LocalDB is not available; skipping database integration test.");
        }

        await using var db = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
        await db.Database.EnsureCreatedAsync();

        var options = new AiOptions { Enabled = true };
        var service = new AiService(db, new HeuristicAiProvider(), Options.Create(options));
        var userId = Guid.NewGuid();

        await service.GenerateAsync(userId, AiFeatures.Quiz, "Test", null, CancellationToken.None);

        var count = await db.AiUsageRecords.CountAsync(u => u.UserId == userId);
        Assert.AreEqual(1, count);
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
}

internal static class NullLogger<T> where T : class
{
    public static Microsoft.Extensions.Logging.ILogger<T> Instance =>
        Microsoft.Extensions.Logging.Abstractions.NullLogger<T>.Instance;
}