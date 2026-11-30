using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class GradebookAuthorizationTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ClaimsPrincipal Principal(Guid userId, params string[] permissions)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        claims.AddRange(permissions.Select(p => new Claim(PermissionCatalog.ClaimType, p)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private static GradebookController BuildController(ApplicationDbContext db, ClaimsPrincipal user)
    {
        var controller = new GradebookController(db, new GradeCalculationService(db))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            }
        };
        return controller;
    }

    private static Guid AddCourse(ApplicationDbContext db, Guid instructorUserId)
    {
        var id = Guid.NewGuid();
        db.Courses.Add(new Course { Id = id, Title = "Test Course", InstructorUserId = instructorUserId });
        return id;
    }

    [TestMethod]
    public async Task Student_CannotAdjustGrade()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.AdjustGrade(courseId, studentId, new GradebookController.AdjustRequest(5m, "hack"), CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task Student_CannotCreateCategory()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.CreateCategory(courseId, new GradebookController.CategoryRequest("Quizzes", GradeCategoryType.Quiz, 50, 0), CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task Student_CannotReadAdjustmentHistory()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.GetHistory(courseId, studentId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task NonOwnerInstructor_CannotReadGradebook()
    {
        using var db = NewContext();
        var ownerId = Guid.NewGuid();
        var otherInstructorId = Guid.NewGuid();
        var courseId = AddCourse(db, ownerId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(otherInstructorId));
        var result = await controller.GetGradebook(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task OwnerInstructor_CanAdjustGrade()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(instructorId));
        var result = await controller.AdjustGrade(courseId, studentId, new GradebookController.AdjustRequest(5m, "extra credit"), CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task ReviewerWithClaim_CanAdjustAnyCourse()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(reviewerId, PermissionCatalog.CoursesReview));
        var result = await controller.AdjustGrade(courseId, studentId, new GradebookController.AdjustRequest(3m, "moderation"), CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task OwnerInstructor_CanReadAdjustmentHistory()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(instructorId));
        var result = await controller.GetHistory(courseId, studentId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task Student_CannotUpdateConfig()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var request = new GradebookController.ConfigRequest(50, GradeScale.Letter, 0m, true, true, true, true);
        var result = await controller.UpdateConfig(courseId, request, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task Student_CannotRecalculateGrades()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.Recalculate(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task Student_CannotExportReport()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.Report(courseId, "csv", CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task Student_CannotUpsertManualScore()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        var categoryId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        db.GradeCategories.Add(new GradeCategory { Id = categoryId, CourseId = courseId, Name = "Practical", Type = GradeCategoryType.Practical, Weight = 100 });
        db.ManualAssessments.Add(new ManualAssessment { Id = assessmentId, CourseId = courseId, CategoryId = categoryId, Title = "Skills", MaxMarks = 100 });
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.UpsertScore(courseId, assessmentId, studentId, new GradebookController.ScoreRequest(90m, false, null), CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task Student_CannotReadGradebook()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = AddCourse(db, instructorId);
        await db.SaveChangesAsync();

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.GetGradebook(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }
}