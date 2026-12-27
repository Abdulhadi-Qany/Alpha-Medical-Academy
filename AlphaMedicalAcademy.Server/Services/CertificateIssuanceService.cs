using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Storage;
using AlphaMedicalAcademy.Server.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

public sealed class CertificateEligibilityException(IReadOnlyList<string> outstanding)
    : Exception(string.Join(" ", outstanding))
{
    public IReadOnlyList<string> Outstanding { get; } = outstanding;
}

public sealed record IssuanceResult(bool Created, CourseCertificate Certificate);

public sealed class CertificateIssuanceService(
    ApplicationDbContext dbContext,
    CertificateEligibilityService eligibilityService,
    CertificatePdfService pdfService,
    IStorageProvider storageProvider,
    IHubContext<DashboardHub>? dashboardHub = null)
{
    public async Task<IssuanceResult> IssueAsync(Guid enrollmentId, Guid? templateId, bool requireEligibility, CancellationToken cancellationToken, Guid? approvedByUserId = null)
    {
        var enrollment = await dbContext.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == enrollmentId, cancellationToken)
            ?? throw new InvalidOperationException("Enrollment not found.");

        var existing = await dbContext.CourseCertificates
            .FirstOrDefaultAsync(c => c.EnrollmentId == enrollmentId, cancellationToken);
        if (existing is not null) return new IssuanceResult(false, existing);

        if (requireEligibility)
        {
            var evaluation = await eligibilityService.EvaluateAsync(enrollment.CourseId, enrollment.StudentUserId, cancellationToken);
            if (!evaluation.IsEligible)
                throw new CertificateEligibilityException(evaluation.OutstandingRequirements);
        }

        var template = templateId is Guid requestedTemplateId
            ? await dbContext.CertificateTemplates.FirstOrDefaultAsync(t => t.Id == requestedTemplateId, cancellationToken)
            : await dbContext.CertificateTemplates.FirstOrDefaultAsync(t => t.IsDefault, cancellationToken);

        var instructorName = enrollment.Course.InstructorUserId is Guid instructorId
            ? await dbContext.Users.Where(u => u.Id == instructorId)
                .Select(u => (u.FirstName + " " + u.LastName).Trim()).FirstOrDefaultAsync(cancellationToken)
            : null;

        // Determine certificate type based on course settings or default to Completion
        var certificateType = enrollment.Course.CertificateType > 0 ? enrollment.Course.CertificateType : CertificateType.Completion;
        var learningHours = enrollment.Course.LearningHours;

        // A manual (administrative) issuance records the approval that satisfies the approval rule.
        if (!requireEligibility && approvedByUserId is Guid approver
            && !await dbContext.CertificateApprovals.AnyAsync(a => a.EnrollmentId == enrollmentId, cancellationToken))
        {
            dbContext.CertificateApprovals.Add(new CertificateApproval
            {
                Id = Guid.NewGuid(),
                EnrollmentId = enrollmentId,
                ApprovedByUserId = approver,
                Notes = "Approved via manual certificate issuance"
            });
        }

        var now = DateTimeOffset.UtcNow;
        var certificate = new CourseCertificate
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollmentId,
            CertificateNumber = CertificateCodes.NewNumber(),
            VerificationCode = CertificateCodes.NewVerificationCode(),
            VerificationToken = CertificateCodes.NewVerificationCode(),
            RecipientName = $"{enrollment.Student.FirstName} {enrollment.Student.LastName}".Trim(),
            CourseTitle = enrollment.Course.Title,
            InstructorName = instructorName,
            CompletionDateUtc = now,
            IssuedAtUtc = now,
            Status = CertificateStatus.Issued,
            CertificateType = certificateType,
            LearningHours = learningHours,
            TemplateId = template?.Id
        };
        dbContext.CourseCertificates.Add(certificate);

        try
        {
            var pdfBytes = pdfService.Generate(certificate, template);
            using var pdfStream = new System.IO.MemoryStream(pdfBytes);
            var upload = await storageProvider.UploadAsync(pdfStream, $"certificates/{certificate.Id}.pdf", "application/pdf", $"certificate-{certificate.CertificateNumber}.pdf", cancellationToken);
            certificate.PdfStorageKey = upload.StorageKey;
        }
        catch
        {
            // Leave PdfStorageKey null; download will regenerate.
        }

        dbContext.InAppNotifications.Add(new InAppNotification
        {
            Id = Guid.NewGuid(),
            RecipientUserId = enrollment.StudentUserId,
            Type = "CertificateIssued",
            Title = "Course certificate issued",
            Message = $"Your completion certificate for {enrollment.Course.Title} is ready.",
            Link = $"/certificates/verify/{certificate.CertificateNumber}?code={certificate.VerificationCode}",
            CreatedAtUtc = now
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            if (dashboardHub is not null)
            {
                await dashboardHub.Clients.Group(DashboardHub.UserGroup(enrollment.StudentUserId)).SendAsync(
                    "dashboardUpdated",
                    new { type = "certificateIssued", certificateId = certificate.Id, enrollmentId, studentId = enrollment.StudentUserId },
                    cancellationToken);
            }
        }
        catch (DbUpdateException)
        {
            dbContext.ChangeTracker.Clear();
            var concurrentlyIssued = await dbContext.CourseCertificates
                .FirstOrDefaultAsync(c => c.EnrollmentId == enrollmentId, cancellationToken);
            if (concurrentlyIssued is not null) return new IssuanceResult(false, concurrentlyIssued);
            throw;
        }

        return new IssuanceResult(true, certificate);
    }

    public async Task ReissueAsync(Guid certificateId, CancellationToken cancellationToken)
    {
        var certificate = await dbContext.CourseCertificates.FirstOrDefaultAsync(c => c.Id == certificateId, cancellationToken)
            ?? throw new InvalidOperationException("Certificate not found.");
        var originalNumber = certificate.CertificateNumber;
        var originalCode = certificate.VerificationCode;
        var originalId = certificate.Id; // Save original ID before any changes
        certificate.CertificateNumber = CertificateCodes.NewNumber();
        certificate.VerificationCode = CertificateCodes.NewVerificationCode();
        certificate.VerificationToken = CertificateCodes.NewVerificationCode();
        certificate.IssuedAtUtc = DateTimeOffset.UtcNow;
        certificate.CompletionDateUtc ??= DateTimeOffset.UtcNow;
        certificate.Status = CertificateStatus.Issued;
        certificate.IsReissued = true;
        certificate.ReissuedFromCertificateId = originalId;
        certificate.RevokedAtUtc = null;
        certificate.RevocationReason = null;
        certificate.RevokedByUserId = null;
        certificate.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}