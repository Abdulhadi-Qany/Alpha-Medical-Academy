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