using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/certificates")]
[Authorize(Policy = PermissionCatalog.CertificatesView)]
public sealed class CertificateAdministrationController(
    ApplicationDbContext dbContext,
    CertificateIssuanceService issuanceService,
    CertificateEligibilityService eligibilityService,
    CertificatePdfService pdfService,
    AutomaticCertificateIssuanceService autoIssuance,
    IStorageProvider storageProvider) : ControllerBase
{
    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics(CancellationToken cancellationToken)
    {
        var total = await dbContext.CourseCertificates.AsNoTracking().CountAsync(cancellationToken);
        var issued = await dbContext.CourseCertificates.AsNoTracking().CountAsync(c => c.Status == CertificateStatus.Issued, cancellationToken);
        var revoked = await dbContext.CourseCertificates.AsNoTracking().CountAsync(c => c.Status == CertificateStatus.Revoked, cancellationToken);
        var templates = await dbContext.CertificateTemplates.AsNoTracking().CountAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var thisMonth = await dbContext.CourseCertificates.AsNoTracking().CountAsync(c => c.IssuedAtUtc >= now.AddDays(-30), cancellationToken);
        return Ok(new { total, issued, revoked, templates, thisMonth });
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] Guid? courseId,
        [FromQuery] CertificateStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.CourseCertificates.AsNoTracking()
            .Include(c => c.Enrollment).ThenInclude(e => e.Student)
            .Include(c => c.Enrollment).ThenInclude(e => e.Course)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.RecipientName.Contains(term) || c.CertificateNumber.Contains(term) || c.CourseTitle.Contains(term));
        }
        if (courseId is Guid cid) query = query.Where(c => c.Enrollment.CourseId == cid);
        if (status is CertificateStatus s) query = query.Where(c => c.Status == s);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.IssuedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => ToItem(c))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("lookup/students")]
    public async Task<IActionResult> LookupStudents([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var term = (search ?? string.Empty).Trim();
        var query = dbContext.Users.AsNoTracking().AsQueryable();
        if (term.Length > 0)
            query = query.Where(u => u.Email.Contains(term) || u.FirstName.Contains(term) || u.LastName.Contains(term));
        var students = await query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Take(20)
            .Select(u => new { u.Id, Name = (u.FirstName + " " + u.LastName).Trim(), u.Email })
            .ToListAsync(cancellationToken);
        return Ok(students);
    }

    [HttpGet("lookup/courses")]
    public async Task<IActionResult> LookupCourses([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var term = (search ?? string.Empty).Trim();
        var query = dbContext.Courses.AsNoTracking().AsQueryable();
        if (term.Length > 0) query = query.Where(c => c.Title.Contains(term));
        var courses = await query.OrderBy(c => c.Title).Take(20)
            .Select(c => new { c.Id, c.Title })
            .ToListAsync(cancellationToken);
        return Ok(courses);
    }

    [HttpPost("issue")]
    [Authorize(Policy = PermissionCatalog.CertificatesManage)]
    public async Task<IActionResult> Issue([FromBody] IssueRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await issuanceService.IssueAsync(request.EnrollmentId, request.TemplateId, requireEligibility: false, cancellationToken, TryGetUserId());
            return result.Created
                ? CreatedAtAction(nameof(GetHistory), new { id = result.Certificate.Id }, ToItem(result.Certificate))
                : Ok(ToItem(result.Certificate));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = ex.Message });
        }
    }

    [HttpPost("bulk-issue")]
    [Authorize(Policy = PermissionCatalog.CertificatesManage)]
    public async Task<IActionResult> BulkIssue([FromBody] BulkIssueRequest request, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken);
        if (course is null) return NotFound();

        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == request.CourseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

        var created = 0;
        var skipped = 0;
        foreach (var enrollmentId in enrollments)
        {
            try
            {
                var result = await issuanceService.IssueAsync(enrollmentId, request.TemplateId, requireEligibility: true, cancellationToken);
                if (result.Created) created++; else skipped++;
            }
            catch (CertificateEligibilityException)
            {
                skipped++;
            }
        }
        return Ok(new { created, skipped, total = enrollments.Count });
    }

    [HttpPost("{id:guid}/revoke")]
    [Authorize(Policy = PermissionCatalog.CertificatesManage)]
    public async Task<IActionResult> Revoke(Guid id, [FromBody] RevokeRequest request, CancellationToken cancellationToken)
    {
        var certificate = await dbContext.CourseCertificates.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (certificate is null) return NotFound();
        if (certificate.Status == CertificateStatus.Revoked) return Ok(ToItem(certificate));

        certificate.Status = CertificateStatus.Revoked;
        certificate.RevokedAtUtc = DateTimeOffset.UtcNow;
        certificate.RevocationReason = string.IsNullOrWhiteSpace(request.Reason) ? "Revoked by administrator" : request.Reason.Trim();
        certificate.RevokedByUserId = TryGetUserId();
        certificate.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToItem(certificate));
    }

    [HttpPost("{id:guid}/reissue")]
    [Authorize(Policy = PermissionCatalog.CertificatesManage)]
    public async Task<IActionResult> Reissue(Guid id, CancellationToken cancellationToken)
    {
        var certificate = await dbContext.CourseCertificates.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (certificate is null) return NotFound();
        await issuanceService.ReissueAsync(id, cancellationToken);
        var updated = await dbContext.CourseCertificates.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        return Ok(ToItem(updated!));
    }

    [HttpPost("{id:guid}/correct")]
    [Authorize(Policy = PermissionCatalog.CertificatesManage)]
    public async Task<IActionResult> Correct(Guid id, [FromBody] CorrectionRequest request, CancellationToken cancellationToken)
    {
        var certificate = await dbContext.CourseCertificates.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (certificate is null) return NotFound();

        // Create a new corrected certificate with updated details
        var corrected = new CourseCertificate
        {
            Id = Guid.NewGuid(),
            EnrollmentId = certificate.EnrollmentId,
            CertificateNumber = certificate.CertificateNumber, // Same certificate number
            VerificationCode = CertificateCodes.NewVerificationCode(), // New verification code
            RecipientName = request.RecipientName ?? certificate.RecipientName,
            CourseTitle = request.CourseTitle ?? certificate.CourseTitle,
            InstructorName = request.InstructorName ?? certificate.InstructorName,
            CompletionDateUtc = request.CompletionDateUtc ?? certificate.CompletionDateUtc,
            IssuedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Status = CertificateStatus.Issued,
            CertificateType = certificate.CertificateType,
            LearningHours = certificate.LearningHours,
            TemplateId = certificate.TemplateId,
            IsCorrected = true,
            CorrectionReason = request.Reason,
            CorrectedFromCertificateId = certificate.Id,
            CorrectedAtUtc = DateTimeOffset.UtcNow,
            CorrectedByUserId = TryGetUserId()
        };

        dbContext.CourseCertificates.Add(corrected);

        // Mark original as corrected (but keep for audit)
        certificate.Status = CertificateStatus.Revoked;
        certificate.RevokedAtUtc = DateTimeOffset.UtcNow;
        certificate.RevocationReason = $"Corrected: {request.Reason}";
        certificate.RevokedByUserId = TryGetUserId();
        certificate.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetHistory), new { id = corrected.Id }, ToItem(corrected));
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var certificate = await dbContext.CourseCertificates
            .Include(c => c.Template)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (certificate is null) return NotFound();

        byte[] pdf;
        if (!string.IsNullOrWhiteSpace(certificate.PdfStorageKey))
        {
            var info = await storageProvider.DownloadAsync(certificate.PdfStorageKey, cancellationToken);
            if (info is not null)
            {
                using var ms = new System.IO.MemoryStream();
                await info.Content.CopyToAsync(ms, cancellationToken);
                pdf = ms.ToArray();
                var fileNameStored = $"certificate-{certificate.CertificateNumber}.pdf";
                return File(pdf, "application/pdf", fileNameStored);
            }
        }

        try
        {
            pdf = pdfService.Generate(certificate, certificate.Template);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ProblemDetails { Status = 500, Title = "Certificate PDF could not be generated.", Detail = ex.Message });
        }

        // Persist generated PDF for future downloads.
        try
        {
            using var stream = new System.IO.MemoryStream(pdf);
            var upload = await storageProvider.UploadAsync(stream, $"certificates/{certificate.Id}.pdf", "application/pdf", $"certificate-{certificate.CertificateNumber}.pdf", cancellationToken);
            certificate.PdfStorageKey = upload.StorageKey;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Ignore storage failures; return generated PDF.
        }

        var fileName = $"certificate-{certificate.CertificateNumber}.pdf";
        return File(pdf, "application/pdf", fileName);
    }

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var exists = await dbContext.CourseCertificates.AnyAsync(c => c.Id == id, cancellationToken);
        if (!exists) return NotFound();
        var history = await dbContext.CertificateVerificationLogs.AsNoTracking()
            .Where(l => l.CertificateId == id)
            .OrderByDescending(l => l.VerifiedAtUtc)
            .Select(l => new { l.Id, l.Result, l.Method, l.IpAddress, l.UserAgent, l.VerifiedAtUtc })
            .ToListAsync(cancellationToken);
        return Ok(history);
    }

    [HttpPost("attendance")]
    [Authorize(Policy = PermissionCatalog.CertificatesManage)]
    public async Task<IActionResult> RecordAttendance([FromBody] AttendanceRequest request, CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.Enrollments.AsNoTracking().FirstOrDefaultAsync(e => e.Id == request.EnrollmentId, cancellationToken);
        if (enrollment is null) return NotFound();

        var existing = await dbContext.AttendanceRecords
            .FirstOrDefaultAsync(a => a.EnrollmentId == request.EnrollmentId && a.SessionDateUtc == request.SessionDateUtc, cancellationToken);
        if (existing is null)
        {
            existing = new AttendanceRecord { Id = Guid.NewGuid(), EnrollmentId = request.EnrollmentId, SessionDateUtc = request.SessionDateUtc };
            dbContext.AttendanceRecords.Add(existing);
        }
        existing.Status = request.Status;
        existing.Notes = request.Notes;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(existing);
    }

    [HttpPost("{enrollmentId:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.CertificatesManage)]
    public async Task<IActionResult> Approve(Guid enrollmentId, [FromBody] ApprovalRequest request, CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.Enrollments.AsNoTracking().FirstOrDefaultAsync(e => e.Id == enrollmentId, cancellationToken);
        if (enrollment is null) return NotFound();

        var approval = await dbContext.CertificateApprovals.FirstOrDefaultAsync(a => a.EnrollmentId == enrollmentId, cancellationToken);
        if (approval is null)
        {
            approval = new CertificateApproval { Id = Guid.NewGuid(), EnrollmentId = enrollmentId, ApprovedByUserId = TryGetUserId() ?? Guid.Empty };
            dbContext.CertificateApprovals.Add(approval);
        }
        approval.Notes = request.Notes;
        approval.ApprovedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        // Granting approval may make the student eligible — issue automatically if so.
        try { await autoIssuance.EvaluateAndIssueAsync(enrollment.StudentUserId, enrollment.CourseId, cancellationToken); }
        catch { /* best-effort */ }

        return Ok(approval);
    }

    private Guid? TryGetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;

    private static object ToItem(CourseCertificate c) => new
    {
        c.Id,
        c.EnrollmentId,
        c.CertificateNumber,
        c.VerificationCode,
        c.RecipientName,
        c.CourseTitle,
        c.InstructorName,
        c.CompletionDateUtc,
        c.IssuedAtUtc,
        status = c.Status.ToString(),
        c.RevokedAtUtc,
        c.RevocationReason,
        c.TemplateId,
        c.VerificationCount,
        c.LastVerifiedAtUtc,
        c.IsReissued,
        c.CertificateType,
        c.LearningHours,
        StudentUserId = c.Enrollment?.StudentUserId,
        CourseId = c.Enrollment?.CourseId
    };

    public sealed record IssueRequest(Guid EnrollmentId, Guid? TemplateId);
    public sealed record BulkIssueRequest(Guid CourseId, Guid? TemplateId);
    public sealed record RevokeRequest(string? Reason);
    public sealed record AttendanceRequest(Guid EnrollmentId, DateTimeOffset SessionDateUtc, AttendanceStatus Status, string? Notes);
    public sealed record ApprovalRequest(string? Notes);
    public sealed record CorrectionRequest(string? RecipientName, string? CourseTitle, string? InstructorName, DateTimeOffset? CompletionDateUtc, string Reason);
}