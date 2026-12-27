using System.Security.Claims;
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
public sealed class CertificateManagementTests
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

    private static async Task<(Guid EnrollmentId, Guid StudentId, CourseCertificate Certificate)> SeedIssuedAsync(ApplicationDbContext db)
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Ada", LastName = "Lovelace", Email = "ada@test.com", UserName = "ada" });
        db.Courses.Add(new Course { Id = courseId, Title = "Anatomy", Status = CourseStatus.Published, CertificateAvailable = true });
        var enrollmentId = Guid.NewGuid();
        db.Enrollments.Add(new Enrollment { Id = enrollmentId, CourseId = courseId, StudentUserId = studentId, Status = EnrollmentStatus.Active });
        db.CertificateTemplates.Add(new CertificateTemplate { Id = Guid.NewGuid(), Name = "Default", IsDefault = true, Heading = "Certificate of Completion" });
        await db.SaveChangesAsync();

        var service = new CertificateIssuanceService(db, new CertificateEligibilityService(db), NewPdfService(), NewStorageProvider());
        var result = await service.IssueAsync(enrollmentId, null, requireEligibility: false, CancellationToken.None);
        return (enrollmentId, studentId, result.Certificate);
    }

    private static CertificatesController BuildController(ApplicationDbContext db)
    {
        var controller = new CertificatesController(db, new CertificateEligibilityService(db), new CertificateIssuanceService(db, new CertificateEligibilityService(db), NewPdfService(), NewStorageProvider()))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return controller;
    }

    [TestMethod]
    public async Task IssueAsync_PreventsDuplicateIssuance()
    {
        using var db = NewContext();
        var (enrollmentId, _, first) = await SeedIssuedAsync(db);
        var service = new CertificateIssuanceService(db, new CertificateEligibilityService(db), NewPdfService(), NewStorageProvider());

        var second = await service.IssueAsync(enrollmentId, null, requireEligibility: false, CancellationToken.None);

        Assert.IsFalse(second.Created);
        Assert.AreEqual(first.Id, second.Certificate.Id);
        Assert.AreEqual(1, await db.CourseCertificates.CountAsync());
    }

    [TestMethod]
    public async Task IssuedCertificate_HasUniqueNumberAndCode()
    {
        using var db = NewContext();
        var (_, _, certificate) = await SeedIssuedAsync(db);

        Assert.AreEqual(32, certificate.CertificateNumber.Length);
        Assert.IsFalse(string.IsNullOrWhiteSpace(certificate.VerificationCode));
        Assert.AreEqual(CertificateStatus.Issued, certificate.Status);
    }

    [TestMethod]
    public async Task VerifyCertificate_ValidCode_ReturnsValid()
    {
        using var db = NewContext();
        var (_, _, certificate) = await SeedIssuedAsync(db);
        var controller = BuildController(db);

        var result = await controller.VerifyCertificate(certificate.CertificateNumber, certificate.VerificationCode, CancellationToken.None);

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        var verification = (CertificatesController.VerificationResponse)ok!.Value!;
        Assert.IsTrue(verification.IsValid);
        Assert.AreEqual("Issued", verification.Status);
    }

    [TestMethod]
    public async Task VerifyCertificate_WrongCode_ReturnsNotFound()
    {
        using var db = NewContext();
        var (_, _, certificate) = await SeedIssuedAsync(db);
        var controller = BuildController(db);

        var result = await controller.VerifyCertificate(certificate.CertificateNumber, "WRONGCODE", CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
    }

    [TestMethod]
    public async Task VerifyCertificate_RevokedCertificate_IsNotValid()
    {
        using var db = NewContext();
        var (_, _, certificate) = await SeedIssuedAsync(db);
        certificate.Status = CertificateStatus.Revoked;
        certificate.RevokedAtUtc = DateTimeOffset.UtcNow;
        certificate.RevocationReason = "Academic integrity";
        await db.SaveChangesAsync();
        var controller = BuildController(db);

        var result = await controller.VerifyCertificate(certificate.CertificateNumber, certificate.VerificationCode, CancellationToken.None);

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        var verification = (CertificatesController.VerificationResponse)ok!.Value!;
        Assert.IsFalse(verification.IsValid);
        Assert.AreEqual("Revoked", verification.Status);
        Assert.IsNotNull(verification.RevokedAtUtc);
    }

    [TestMethod]
    public async Task VerifyCertificate_LogsVerificationAttempt()
    {
        using var db = NewContext();
        var (_, _, certificate) = await SeedIssuedAsync(db);
        var controller = BuildController(db);

        await controller.VerifyCertificate(certificate.CertificateNumber, certificate.VerificationCode, CancellationToken.None);

        var log = await db.CertificateVerificationLogs.SingleAsync();
        Assert.AreEqual(CertificateVerificationResult.Valid, log.Result);
        Assert.AreEqual(certificate.CertificateNumber, log.CertificateNumber);
    }

    [TestMethod]
    public async Task ReissueAsync_GeneratesNewNumberAndCode()
    {
        using var db = NewContext();
        var (_, _, certificate) = await SeedIssuedAsync(db);
        var oldNumber = certificate.CertificateNumber;
        var oldCode = certificate.VerificationCode;
        var service = new CertificateIssuanceService(db, new CertificateEligibilityService(db), NewPdfService(), NewStorageProvider());

        await service.ReissueAsync(certificate.Id, CancellationToken.None);

        var updated = await db.CourseCertificates.SingleAsync(c => c.Id == certificate.Id);
        Assert.AreNotEqual(oldNumber, updated.CertificateNumber);
        Assert.AreNotEqual(oldCode, updated.VerificationCode);
        Assert.IsTrue(updated.IsReissued);
        Assert.AreEqual(CertificateStatus.Issued, updated.Status);
    }

    [TestMethod]
    public void PdfService_GeneratesPrintablePdf()
    {
        var certificate = new CourseCertificate
        {
            Id = Guid.NewGuid(),
            CertificateNumber = CertificateCodes.NewNumber(),
            VerificationCode = CertificateCodes.NewVerificationCode(),
            RecipientName = "Ada Lovelace",
            CourseTitle = "Human Anatomy",
            InstructorName = "Dr. Nightingale",
            IssuedAtUtc = DateTimeOffset.UtcNow,
            CompletionDateUtc = DateTimeOffset.UtcNow,
            Status = CertificateStatus.Issued
        };
        var template = new CertificateTemplate
        {
            Id = Guid.NewGuid(),
            Name = "Default",
            Heading = "Certificate of Completion",
            BorderColor = "#0b3d91",
            BackgroundColor = "#ffffff",
            BorderWidth = 3,
            SignatureFieldsJson = "[{\"name\":\"Dean\",\"title\":\"Academic Dean\"}]"
        };
        var options = Options.Create(new ApplicationFoundationOptions { ClientBaseUrl = "https://localhost:48840" });
        var service = new CertificatePdfService(options);

        var bytes = service.Generate(certificate, template);

        Assert.IsTrue(bytes.Length > 1000, "PDF should contain a rendered page.");
        Assert.AreEqual((byte)'%', bytes[0]);
        Assert.AreEqual((byte)'P', bytes[1]);
        Assert.AreEqual((byte)'D', bytes[2]);
    }
}