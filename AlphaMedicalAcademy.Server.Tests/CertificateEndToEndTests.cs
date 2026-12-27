using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using AlphaMedicalAcademy.Server.Services.Storage;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class CertificateEndToEndTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static CertificatePdfService NewPdfService() =>
        new(Options.Create(new ApplicationFoundationOptions { ClientBaseUrl = "https://localhost:48840" }));

    private static IStorageProvider NewStorageProvider() =>
        new LocalStorageProvider(Options.Create(new StorageOptions()));

    private static (Guid StudentId, Guid CourseId, Guid EnrollmentId) SeedEnrollment(ApplicationDbContext db)
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var enrollmentId = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Grace", LastName = "Hopper", Email = "grace@test.com", UserName = "grace" });
        db.Courses.Add(new Course { Id = courseId, Title = "Pharmacology", Status = CourseStatus.Published, CertificateAvailable = true });
        db.Enrollments.Add(new Enrollment { Id = enrollmentId, CourseId = courseId, StudentUserId = studentId, Status = EnrollmentStatus.Active });
        db.CertificateTemplates.Add(new CertificateTemplate { Id = Guid.NewGuid(), Name = "Default", IsDefault = true, Heading = "Certificate of Completion" });
        return (studentId, courseId, enrollmentId);
    }

    private static CertificatesController BuildVerifyController(ApplicationDbContext db)
    {
        var eligibility = new CertificateEligibilityService(db);
        var issuance = new CertificateIssuanceService(db, eligibility, NewPdfService(), NewStorageProvider());
        return new CertificatesController(db, eligibility, issuance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private static CertificateAdministrationController BuildAdminController(ApplicationDbContext db)
    {
        var eligibility = new CertificateEligibilityService(db);
        var issuance = new CertificateIssuanceService(db, eligibility, NewPdfService(), NewStorageProvider());
        var auto = new AutomaticCertificateIssuanceService(db, eligibility, issuance);
        var pdf = new CertificatePdfService(Options.Create(new ApplicationFoundationOptions { ClientBaseUrl = "https://localhost:48840" }));
        return new CertificateAdministrationController(db, issuance, eligibility, pdf, auto, NewStorageProvider())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [TestMethod]
    public async Task EndToEnd_AutoIssue_Verify_AndRevoke()
    {
        using var db = NewContext();
        var (studentId, courseId, _) = SeedEnrollment(db);
        await db.SaveChangesAsync();

        var eligibility = new CertificateEligibilityService(db);
        var issuance = new CertificateIssuanceService(db, eligibility, NewPdfService(), NewStorageProvider());
        var auto = new AutomaticCertificateIssuanceService(db, eligibility, issuance);

        var first = await auto.EvaluateAndIssueAsync(studentId, courseId, CancellationToken.None);
        var duplicate = await auto.EvaluateAndIssueAsync(studentId, courseId, CancellationToken.None);

        Assert.IsTrue(first);
        Assert.IsFalse(duplicate);
        Assert.AreEqual(1, await db.CourseCertificates.CountAsync());
        var certificate = await db.CourseCertificates.SingleAsync();

        var verifyController = BuildVerifyController(db);
        var validResult = (OkObjectResult)await verifyController.VerifyCertificate(certificate.CertificateNumber, certificate.VerificationCode, CancellationToken.None);
        var valid = (CertificatesController.VerificationResponse)validResult.Value!;
        Assert.IsTrue(valid.IsValid);
        Assert.AreEqual("Issued", valid.Status);

        var pdf = new CertificatePdfService(Options.Create(new ApplicationFoundationOptions { ClientBaseUrl = "https://localhost:48840" }));
        var template = await db.CertificateTemplates.SingleAsync();
        Assert.IsTrue(pdf.Generate(certificate, template).Length > 1000);

        var admin = BuildAdminController(db);
        await admin.Revoke(certificate.Id, new CertificateAdministrationController.RevokeRequest("Academic integrity"), CancellationToken.None);

        var revokedResult = (OkObjectResult)await verifyController.VerifyCertificate(certificate.CertificateNumber, certificate.VerificationCode, CancellationToken.None);
        var revoked = (CertificatesController.VerificationResponse)revokedResult.Value!;
        Assert.IsFalse(revoked.IsValid);
        Assert.AreEqual("Revoked", revoked.Status);
        Assert.IsNotNull(revoked.RevokedAtUtc);
    }

    [TestMethod]
    public async Task AttendanceRule_EnforcedWhenRecorded()
    {
        using var db = NewContext();
        var (_, courseId, enrollmentId) = SeedEnrollment(db);
        db.CertificateEligibilityRules.Add(new CertificateEligibilityRule
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            RequirementType = CertificateEligibilityType.Attendance,
            Threshold = 80m,
            IsActive = true
        });
        db.AttendanceRecords.Add(new AttendanceRecord { Id = Guid.NewGuid(), EnrollmentId = enrollmentId, SessionDateUtc = DateTimeOffset.UtcNow, Status = AttendanceStatus.Present });
        db.AttendanceRecords.Add(new AttendanceRecord { Id = Guid.NewGuid(), EnrollmentId = enrollmentId, SessionDateUtc = DateTimeOffset.UtcNow.AddDays(1), Status = AttendanceStatus.Absent });
        await db.SaveChangesAsync();

        var eligibility = new CertificateEligibilityService(db);
        var evaluation = await eligibility.EvaluateAsync(courseId, (await db.Enrollments.SingleAsync(e => e.Id == enrollmentId)).StudentUserId, CancellationToken.None);

        Assert.IsFalse(evaluation.IsEligible);
        Assert.AreEqual(50m, evaluation.AttendancePercent);
        Assert.IsTrue(evaluation.OutstandingRequirements.Any(r => r.Contains("attendance", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public async Task AdministrativeApprovalRule_BlocksUntilApproved()
    {
        using var db = NewContext();
        var (studentId, courseId, enrollmentId) = SeedEnrollment(db);
        db.CertificateEligibilityRules.Add(new CertificateEligibilityRule
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            RequirementType = CertificateEligibilityType.AdministrativeApproval,
            Threshold = 1m,
            IsRequired = true,
            IsActive = true
        });
        await db.SaveChangesAsync();

        var eligibility = new CertificateEligibilityService(db);
        var before = await eligibility.EvaluateAsync(courseId, studentId, CancellationToken.None);
        Assert.IsFalse(before.IsEligible);
        Assert.IsFalse(before.HasAdministrativeApproval);

        db.CertificateApprovals.Add(new CertificateApproval { Id = Guid.NewGuid(), EnrollmentId = enrollmentId, ApprovedByUserId = Guid.NewGuid() });
        await db.SaveChangesAsync();

        var after = await eligibility.EvaluateAsync(courseId, studentId, CancellationToken.None);
        Assert.IsTrue(after.HasAdministrativeApproval);
        Assert.IsTrue(after.IsEligible);
    }
}