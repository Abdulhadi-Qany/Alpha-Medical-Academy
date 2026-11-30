using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

// Event-driven issuance: called after a lesson is completed or an assessment/exam is graded.
// Issues a certificate automatically once the student becomes eligible and none exists yet.
public sealed class AutomaticCertificateIssuanceService(
    ApplicationDbContext dbContext,
    CertificateEligibilityService eligibilityService,
    CertificateIssuanceService issuanceService,
    INotificationService? notifications = null)
{
    public async Task<bool> EvaluateAndIssueAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.Enrollments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.StudentUserId == studentId && e.CourseId == courseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed), cancellationToken);
        if (enrollment is null) return false;

        if (await dbContext.CourseCertificates.AnyAsync(c => c.EnrollmentId == enrollment.Id, cancellationToken))
            return false;

        var evaluation = await eligibilityService.EvaluateAsync(courseId, studentId, cancellationToken);
        if (!evaluation.IsEligible) return false;

        var result = await issuanceService.IssueAsync(enrollment.Id, templateId: null, requireEligibility: false, cancellationToken);
        if (result.Created && notifications is not null)
        {
            await notifications.NotifyAsync(studentId, NotificationCategory.Certificate,
                "Your certificate is ready",
                $"Congratulations! Your certificate for {result.Certificate.CourseTitle} has been issued.",
                link: $"/certificates/verify/{result.Certificate.CertificateNumber}", type: "Certificate",
                dedupeKey: $"cert:{result.Certificate.CertificateNumber}",
                emailTemplateKey: "certificate", cancellationToken: cancellationToken);
        }

        return result.Created;
    }
}