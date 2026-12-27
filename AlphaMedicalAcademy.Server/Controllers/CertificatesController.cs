using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/certificates")]
public sealed class CertificatesController(
    ApplicationDbContext dbContext,
    CertificateEligibilityService eligibilityService,
    CertificateIssuanceService issuanceService,
    INotificationService? notifications = null) : ControllerBase
{
    [Authorize]
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyCertificates(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var certificates = await dbContext.CourseCertificates.AsNoTracking()
            .Where(c => c.Enrollment.StudentUserId == studentId)
            .OrderByDescending(c => c.IssuedAtUtc)
            .Select(c => new
            {
                c.CertificateNumber,
                c.CourseTitle,
                c.InstructorName,
                c.CertificateType,
                c.IssuedAtUtc,
                c.Status,
                c.RevokedAtUtc,
                c.RevocationReason
            })
            .ToListAsync(cancellationToken);
        return Ok(certificates);
    }
    public async Task<IActionResult> GetCourseCertificateStatus(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var enrollment = await FindEnrollmentAsync(studentId, courseId, cancellationToken);
        if (enrollment is null) return NotFound();

        var evaluation = await eligibilityService.EvaluateAsync(courseId, studentId, cancellationToken);
        var certificate = await dbContext.CourseCertificates.AsNoTracking()
            .SingleOrDefaultAsync(item => item.EnrollmentId == enrollment.Id, cancellationToken);
        return Ok(ToStatus(enrollment.Course, evaluation, certificate));
    }

    [Authorize]
    [HttpPost("courses/{courseId:guid}/issue")]
    public async Task<IActionResult> IssueCourseCertificate(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var enrollment = await FindEnrollmentAsync(studentId, courseId, cancellationToken);
        if (enrollment is null) return NotFound();

        try
        {
            var result = await issuanceService.IssueAsync(enrollment.Id, templateId: null, requireEligibility: true, cancellationToken);
            if (result.Created)
            {
                if (notifications is not null)
                {
                    await notifications.NotifyAsync(studentId, NotificationCategory.Certificate,
                        "Your certificate is ready",
                        $"Congratulations! Your certificate for {result.Certificate.CourseTitle} has been issued.",
                        link: $"/certificates/verify/{result.Certificate.CertificateNumber}", type: "Certificate",
                        dedupeKey: $"cert:{result.Certificate.CertificateNumber}",
                        emailTemplateKey: "certificate", cancellationToken: cancellationToken);
                }
            }

            return result.Created
                ? CreatedAtAction(nameof(VerifyCertificate), new { certificateNumber = result.Certificate.CertificateNumber }, ToCertificateResponse(result.Certificate))
                : Ok(ToCertificateResponse(result.Certificate));
        }
        catch (CertificateEligibilityException ex)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The certificate requirements have not been met.",
                Detail = string.Join(" ", ex.Outstanding)
            });
        }
    }

    [AllowAnonymous]
    [HttpGet("verify/{certificateNumber}")]
    public async Task<IActionResult> VerifyCertificate(string certificateNumber, [FromQuery] string? code, CancellationToken cancellationToken)
    {
        var normalized = certificateNumber.Trim().ToLowerInvariant();
        var method = string.IsNullOrWhiteSpace(code) ? CertificateVerificationMethod.PublicLink : CertificateVerificationMethod.VerificationCode;

        if (normalized.Length != 32 || !Guid.TryParseExact(normalized, "N", out _))
        {
            await LogAsync(null, normalized, CertificateVerificationResult.NotFound, method, cancellationToken);
            return NotFound();
        }

        var certificate = await dbContext.CourseCertificates
            .FirstOrDefaultAsync(item => item.CertificateNumber == normalized, cancellationToken);
        if (certificate is null || (certificate.VerificationCode is { Length: > 0 } && certificate.VerificationCode != code))
        {
            await LogAsync(certificate?.Id, normalized, CertificateVerificationResult.NotFound, method, cancellationToken);
            return NotFound();
        }

        var result = certificate.Status == CertificateStatus.Revoked
            ? CertificateVerificationResult.Revoked
            : CertificateVerificationResult.Valid;
        certificate.VerificationCount += 1;
        certificate.LastVerifiedAtUtc = DateTimeOffset.UtcNow;
        await LogAsync(certificate.Id, normalized, result, method, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Only authorized public information is disclosed.
        return Ok(new VerificationResponse(
            certificate.CertificateNumber,
            certificate.RecipientName,
            certificate.CourseTitle,
            certificate.IssuedAtUtc,
            certificate.Status == CertificateStatus.Issued,
            certificate.Status.ToString(),
            certificate.RevokedAtUtc));
    }

    [AllowAnonymous]
    [HttpGet("verify-token/{token}")]
    public async Task<IActionResult> VerifyByToken(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return NotFound();
        }

        var certificate = await dbContext.CourseCertificates
            .FirstOrDefaultAsync(item => item.VerificationToken == token, cancellationToken);
        if (certificate is null)
        {
            return NotFound();
        }

        var result = certificate.Status == CertificateStatus.Revoked
            ? CertificateVerificationResult.Revoked
            : CertificateVerificationResult.Valid;
        certificate.VerificationCount += 1;
        certificate.LastVerifiedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new VerificationResponse(
            certificate.CertificateNumber,
            certificate.RecipientName,
            certificate.CourseTitle,
            certificate.IssuedAtUtc,
            certificate.Status == CertificateStatus.Issued,
            certificate.Status.ToString(),
            certificate.RevokedAtUtc));
    }

    private async Task LogAsync(Guid? certificateId, string certificateNumber, CertificateVerificationResult result,
        CertificateVerificationMethod method, CancellationToken cancellationToken)
    {
        dbContext.CertificateVerificationLogs.Add(new CertificateVerificationLog
        {
            Id = Guid.NewGuid(),
            CertificateId = certificateId,
            CertificateNumber = certificateNumber,
            Result = result,
            Method = method,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString(),
            VerifiedAtUtc = DateTimeOffset.UtcNow
        });
    }

    private Task<Enrollment?> FindEnrollmentAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
        dbContext.Enrollments.AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .SingleOrDefaultAsync(enrollment => enrollment.StudentUserId == studentId
                && enrollment.CourseId == courseId
                && (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Completed)
                && enrollment.Course.Status == CourseStatus.Published, cancellationToken);

    private static CertificateStatusResponse ToStatus(Course course, EligibilityEvaluation evaluation, CourseCertificate? certificate) =>
        new(course.Id, course.Title, evaluation.CertificateAvailable, evaluation.TotalLessons,
            evaluation.CompletedLessons, evaluation.RequiredAssessments, evaluation.PassedAssessments,
            evaluation.IsEligible, evaluation.BestExaminationScore, evaluation.MinimumExaminationScore,
            evaluation.TotalAssignments, evaluation.CompletedAssignments,
            certificate is null ? null : ToCertificateResponse(certificate));

    private static CertificateResponse ToCertificateResponse(CourseCertificate certificate) =>
        new(certificate.CertificateNumber, certificate.RecipientName, certificate.CourseTitle,
            certificate.IssuedAtUtc, certificate.VerificationCode, certificate.Status.ToString());

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    public sealed record CertificateStatusResponse(Guid CourseId, string CourseTitle, bool CertificateAvailable,
        int TotalLessons, int CompletedLessons, int RequiredAssessments, int PassedAssessments,
        bool IsEligible, decimal? BestExaminationScore, decimal? MinimumExaminationScore,
        int TotalAssignments, int CompletedAssignments, CertificateResponse? Certificate);

    public sealed record CertificateResponse(string CertificateNumber, string RecipientName,
        string CourseTitle, DateTimeOffset IssuedAtUtc, string? VerificationCode, string Status);

    public sealed record VerificationResponse(string CertificateNumber, string RecipientName,
        string CourseTitle, DateTimeOffset IssuedAtUtc, bool IsValid, string Status, DateTimeOffset? RevokedAtUtc);
}