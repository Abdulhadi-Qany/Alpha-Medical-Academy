using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Ai;
using AlphaMedicalAcademy.Server.Services.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class AnalyticsAiModuleTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    [TestMethod]
    public async Task Analytics_Revenue_ReturnsTableWithColumns()
    {
        await using var db = NewContext();
        var service = new AnalyticsService(db);

        var table = await service.GetAsync("revenue", new AnalyticsFilter(), CancellationToken.None);

        Assert.AreEqual("Revenue", table.Title);
        Assert.AreEqual(2, table.Columns.Count);
        Assert.AreEqual("Month", table.Columns[0].Label);
    }

    [TestMethod]
    public async Task Analytics_UnknownReport_Throws()
    {
        await using var db = NewContext();
        var service = new AnalyticsService(db);
        await AssertThrowsAsync<InvalidOperationException>(
            () => service.GetAsync("does-not-exist", new AnalyticsFilter(), CancellationToken.None));
    }

    [TestMethod]
    public async Task Analytics_CsvExport_ContainsHeader()
    {
        await using var db = NewContext();
        var service = new AnalyticsService(db);
        var table = await service.GetAsync("certificate-issuance", new AnalyticsFilter(), CancellationToken.None);
        var csv = System.Text.Encoding.UTF8.GetString(service.ExportCsv(table));
        Assert.IsTrue(csv.StartsWith("Course,Certificates", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Ai_HeuristicProvider_ReturnsAssistedResultWithDisclaimer()
    {
        await using var db = NewContext();
        var service = BuildAi(db, new AiOptions { Enabled = true });

        var result = await service.GenerateAsync(Guid.NewGuid(), AiFeatures.Quiz, "Cardiology", null, CancellationToken.None);

        Assert.IsTrue(result.AiAssisted);
        Assert.IsTrue(result.RequiresExpertReview);
        Assert.AreEqual("heuristic", result.Provider);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Disclaimer));
        Assert.IsTrue(result.Text.Contains("Cardiology", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Ai_DisabledFeature_ThrowsUnavailable()
    {
        await using var db = NewContext();
        var service = BuildAi(db, new AiOptions { Enabled = true, QuizGeneration = false });

        await AssertThrowsAsync<AiUnavailableException>(
            () => service.GenerateAsync(Guid.NewGuid(), AiFeatures.Quiz, "x", null, CancellationToken.None));
    }

    [TestMethod]
    public async Task Ai_RequestLimit_ThrowsLimit()
    {
        await using var db = NewContext();
        var service = BuildAi(db, new AiOptions { Enabled = true, MaxRequestsPerUserPerDay = 0 });

        await AssertThrowsAsync<AiLimitException>(
            () => service.GenerateAsync(Guid.NewGuid(), AiFeatures.Quiz, "x", null, CancellationToken.None));
    }

    [TestMethod]
    public async Task Ai_RecordsUsage()
    {
        await using var db = NewContext();
        var service = BuildAi(db, new AiOptions { Enabled = true });
        var userId = Guid.NewGuid();

        await service.GenerateAsync(userId, AiFeatures.Summarize, "Some long document text", null, CancellationToken.None);

        Assert.AreEqual(1, await db.AiUsageRecords.CountAsync(u => u.UserId == userId));
    }

    [TestMethod]
    public async Task CourseQA_ReturnsAnswer_WhenEnrolled()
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
            Content = "The heart has four chambers: two atria and two ventricles.",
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

        var qaService = new CourseQaService(db);
        var result = await qaService.AnswerAsync(userId, "How many chambers does the heart have?", 5, CancellationToken.None);

        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Answer));
        Assert.IsTrue(result.Sources.Any(s => s.SourceType == "Lesson"));
        Assert.IsTrue(result.TotalMatches > 0);
    }

    [TestMethod]
    public async Task CourseQA_ReturnsNoContent_WhenNotEnrolled()
    {
        await using var db = NewContext();
        var userId = Guid.NewGuid();

        var qaService = new CourseQaService(db);
        var result = await qaService.AnswerAsync(userId, "Any question?", 5, CancellationToken.None);

        Assert.IsTrue(result.Answer.Contains("not enrolled"));
        Assert.AreEqual(0, result.TotalMatches);
    }

    [TestMethod]
    public async Task Ai_CourseQA_Feature_GeneratesResult()
    {
        await using var db = NewContext();
        var service = BuildAi(db, new AiOptions { Enabled = true, CourseQA = true });

        var result = await service.GenerateAsync(Guid.NewGuid(), AiFeatures.CourseQA, "What is cardiology?", null, CancellationToken.None);

        Assert.IsTrue(result.AiAssisted);
        Assert.IsTrue(result.RequiresExpertReview);
        Assert.AreEqual("heuristic", result.Provider);
        Assert.IsTrue(result.Text.Contains("heuristic", StringComparison.OrdinalIgnoreCase));
    }

    private static AiService BuildAi(ApplicationDbContext db, AiOptions options)
        => new(db, new HeuristicAiProvider(), Options.Create(options));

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