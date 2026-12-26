using AlphaMedicalAcademy.Server.Common;
using AlphaMedicalAcademy.Server.Middleware;
using AlphaMedicalAcademy.Server.Services.BackgroundJobs;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class BackendArchitectureTests
{
    [TestMethod]
    public void ApplicationExceptionTypes_RepresentSafeErrorCategories()
    {
        Assert.IsTrue(typeof(ApplicationServiceException).IsAssignableFrom(typeof(BusinessRuleException)));
        Assert.IsTrue(typeof(ApplicationServiceException).IsAssignableFrom(typeof(ResourceConflictException)));
        Assert.IsTrue(typeof(ApplicationServiceException).IsAssignableFrom(typeof(ResourceNotFoundException)));
    }

    [TestMethod]
    public void OrphanCleanupOptions_HaveSafeDefaults()
    {
        var options = new OrphanCleanupOptions();
        Assert.IsTrue(options.Enabled);
        Assert.IsFalse(options.AutoDeleteOrphans);
        Assert.IsGreaterThan(TimeSpan.Zero, options.MinimumOrphanAge);
        Assert.IsGreaterThan(0, options.MaxFilesPerRun);
        Assert.AreEqual("OrphanCleanup", OrphanCleanupOptions.SectionName);
    }

    [TestMethod]
    public void ApiExceptionMiddleware_IsPresentForCentralizedResponses()
    {
        var invoke = typeof(ApiExceptionMiddleware).GetMethod("InvokeAsync");
        Assert.IsNotNull(invoke);
    }
}
