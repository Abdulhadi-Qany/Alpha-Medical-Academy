using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Data.StudyPlanner;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Tests;

public sealed class TestApplicationDbContext : ApplicationDbContext
{
    public TestApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Completely ignore new entities for test compatibility
        builder.Ignore<Competency>();
        builder.Ignore<CompetencyAssessment>();
        builder.Ignore<StudentCompetencyProgress>();
        builder.Ignore<StudentCompetencyAssessment>();
        builder.Ignore<CompetencyMilestone>();
        builder.Ignore<CompetencyFramework>();
        builder.Ignore<ClinicalCase>();
        builder.Ignore<ClinicalCaseAttachment>();
        builder.Ignore<ClinicalCaseComment>();
        builder.Ignore<QuestionBankItem>();
        builder.Ignore<QuestionReview>();
        builder.Ignore<SpacedRepetitionSettings>();
        builder.Ignore<StudySession>();
        builder.Ignore<StudyPlan>();
        // Dashboard read models (mapped to views, not tables)
        builder.Ignore<StudentDashboardSummary>();
        builder.Ignore<StudentCourseProgress>();
        builder.Ignore<StudentUpcomingActivity>();
        builder.Ignore<StudentScheduleItem>();
        builder.Ignore<StudentNotificationPreview>();
        builder.Ignore<StudentReminder>();
        builder.Ignore<StudentRecentActivity>();
        builder.Ignore<StudentLearningAnalytics>();
    }
}

public static class TestDbContextFactory
{
    public static TestApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new TestApplicationDbContext(options);
    }
}