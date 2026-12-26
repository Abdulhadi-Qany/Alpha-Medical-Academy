using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class DatabaseIntegrityTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [TestMethod]
    public void CriticalEntities_HaveDatabaseOwnershipConstraints()
    {
        using var db = NewContext();
        var model = db.Model;

        AssertUniqueIndex(model, typeof(Enrollment), nameof(Enrollment.StudentUserId), nameof(Enrollment.CourseId));
        AssertUniqueIndex(model, typeof(CourseWishlistItem), nameof(CourseWishlistItem.StudentUserId), nameof(CourseWishlistItem.CourseId));
        AssertUniqueIndex(model, typeof(RefreshToken), nameof(RefreshToken.TokenHash));
        AssertUniqueIndex(model, typeof(PaymentWebhookEvent), nameof(PaymentWebhookEvent.Provider), nameof(PaymentWebhookEvent.EventId));
        AssertUniqueIndex(model, typeof(StudentCourseGrade), nameof(StudentCourseGrade.CourseId), nameof(StudentCourseGrade.StudentUserId));
    }

    [TestMethod]
    public void FinancialAndGradeFields_HaveExplicitPrecision()
    {
        using var db = NewContext();

        AssertPrecision(db.Model, typeof(PaymentTransaction), nameof(PaymentTransaction.Amount), 18, 2);
        AssertPrecision(db.Model, typeof(PaymentRefund), nameof(PaymentRefund.Amount), 10, 2);
        AssertPrecision(db.Model, typeof(Course), nameof(Course.Price), 10, 2);
        AssertPrecision(db.Model, typeof(Course), nameof(Course.LearningHours), 10, 2);
        AssertPrecision(db.Model, typeof(StudentCourseGrade), nameof(StudentCourseGrade.FinalPercentage), 5, 2);
        AssertPrecision(db.Model, typeof(StudentCourseGrade), nameof(StudentCourseGrade.GpaPoints), 3, 2);
        AssertPrecision(db.Model, typeof(ManualAssessment), nameof(ManualAssessment.MaxMarks), 10, 2);
    }

    [TestMethod]
    public void CoreEntities_HaveDatabaseRangeConstraints()
    {
        using var db = NewContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        AssertCheck(model, typeof(Course), "CK_Course_Price_NonNegative");
        AssertCheck(model, typeof(PaymentOrder), "CK_PaymentOrder_Total_NonNegative");
        AssertCheck(model, typeof(PaymentTransaction), "CK_PaymentTransaction_Amount_NonNegative");
        AssertCheck(model, typeof(Enrollment), "CK_Enrollment_AmountPaid_NonNegative");
        AssertCheck(model, typeof(LessonProgress), "CK_LessonProgress_WatchedPercent_Range");
        AssertCheck(model, typeof(StudentCourseGrade), "CK_StudentCourseGrade_FinalPercentage_Range");
    }

    [TestMethod]
    public void HistoricalEntities_HaveSafeDeleteBehavior()
    {
        using var db = NewContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        AssertDeleteBehavior(model, typeof(CourseCertificate), nameof(CourseCertificate.Enrollment), DeleteBehavior.Restrict);
        AssertDeleteBehavior(model, typeof(StudentCourseGrade), nameof(StudentCourseGrade.Student), DeleteBehavior.Restrict);
        AssertDeleteBehavior(model, typeof(PaymentRefund), nameof(PaymentRefund.Transaction), DeleteBehavior.Cascade);
        AssertDeleteBehavior(model, typeof(RefreshToken), nameof(RefreshToken.User), DeleteBehavior.Cascade);
    }

    [TestMethod]
    public void IdentityAndPaymentIdentifiers_HaveUniqueConstraints()
    {
        using var db = NewContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        AssertUniqueIndex(model, typeof(PaymentTransaction),
            nameof(PaymentTransaction.Provider), nameof(PaymentTransaction.IdempotencyKey));
        AssertUniqueIndex(model, typeof(PaymentWebhookEvent),
            nameof(PaymentWebhookEvent.Provider), nameof(PaymentWebhookEvent.EventId));
        AssertUniqueIndex(model, typeof(Enrollment),
            nameof(Enrollment.StudentUserId), nameof(Enrollment.CourseId));
    }

    private static void AssertUniqueIndex(Microsoft.EntityFrameworkCore.Metadata.IModel model, Type entityType, params string[] properties)
    {
        var entity = model.FindEntityType(entityType);
        Assert.IsNotNull(entity);
        Assert.IsTrue(entity!.GetIndexes().Any(index =>
            index.IsUnique
            && index.Properties.Select(property => property.Name).SequenceEqual(properties)));
    }

    private static void AssertPrecision(Microsoft.EntityFrameworkCore.Metadata.IModel model, Type entityType, string propertyName, int precision, int scale)
    {
        var entity = model.FindEntityType(entityType);
        Assert.IsNotNull(entity);
        var property = entity!.FindProperty(propertyName);
        Assert.IsNotNull(property);
        Assert.AreEqual(precision, property!.GetPrecision());
        Assert.AreEqual(scale, property.GetScale());
    }

    private static void AssertCheck(Microsoft.EntityFrameworkCore.Metadata.IModel model, Type entityType, string name)
    {
        var entity = model.FindEntityType(entityType);
        Assert.IsNotNull(entity);
        Assert.IsTrue(entity!.GetCheckConstraints().Any(constraint => constraint.Name == name),
            $"Missing check constraint {name} on {entityType.Name}");
    }

    private static void AssertDeleteBehavior(Microsoft.EntityFrameworkCore.Metadata.IModel model, Type entityType,
        string navigationName, DeleteBehavior expected)
    {
        var entity = model.FindEntityType(entityType);
        Assert.IsNotNull(entity);
        var foreignKey = entity!.GetForeignKeys()
            .SingleOrDefault(fk => fk.DependentToPrincipal?.Name == navigationName);
        Assert.IsNotNull(foreignKey);
        Assert.AreEqual(expected, foreignKey!.DeleteBehavior,
            $"Unexpected delete behavior for {entityType.Name}.{navigationName}");
    }
}
