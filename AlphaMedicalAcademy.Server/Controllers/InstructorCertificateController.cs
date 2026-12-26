using System.Globalization;
using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/certificates")]
[Authorize]
public sealed class InstructorCertificateController(
    ApplicationDbContext dbContext,
    InstructorProfileService profiles,
    CertificateEligibilityService eligibility,
    CertificateIssuanceService issuance,
    CertificatePdfService pdf) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        var certificates = dbContext.CourseCertificates.AsNoTracking()
            .Where(c => courseIds.Contains(c.Enrollment.CourseId));
        var now = DateTimeOffset.UtcNow;
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var eligibleCount = await CountEligibleAsync(profile.Id, courseIds, cancellationToken);
        var dashboard = new
        {
            totalCertificates = await certificates.CountAsync(cancellationToken),
            eligibleStudents = eligibleCount,
            awaitingReview = 0,
            issuedThisMonth = await certificates.CountAsync(c => c.IssuedAtUtc >= monthStart, cancellationToken),
            revoked = await certificates.CountAsync(c => c.Status == CertificateStatus.Revoked, cancellationToken),
            certificateEnabledCourses = await dbContext.Courses.AsNoTracking()
                .CountAsync(c => courseIds.Contains(c.Id) && c.CertificateAvailable, cancellationToken),
            recentCertificates = await certificates
                .OrderByDescending(c => c.IssuedAtUtc).Take(8)
                .Select(c => new
                {
                    c.Id, c.CertificateNumber, c.RecipientName, c.CourseTitle,
                    c.IssuedAtUtc, c.Status, c.CertificateType
                }).ToListAsync(cancellationToken)
        };
        return Ok(dashboard);
    }

    [HttpGet("completion-rules/{courseId:guid}")]
    public async Task<IActionResult> GetCompletionRules(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        var rules = await dbContext.CertificateEligibilityRules.AsNoTracking()
            .Where(r => r.CourseId == courseId && r.IsActive)
            .OrderBy(r => r.RequirementType)
            .ToListAsync(cancellationToken);
        return Ok(new
        {
            courseId,
            course.CertificateAvailable,
            rules = rules.Select(r => new
            {
                r.Id, requirementType = r.RequirementType.ToString(),
                r.Threshold, r.IsRequired, r.IsActive
            })
        });
    }

    [HttpPut("completion-rules/{courseId:guid}")]
    public async Task<IActionResult> UpdateCompletionRules(Guid courseId,
        [FromBody] UpdateCompletionRulesRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (!await CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var course = await dbContext.Courses.SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        course.CertificateAvailable = request.CertificateAvailable;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var existing = await dbContext.CertificateEligibilityRules
            .Where(r => r.CourseId == courseId).ToListAsync(cancellationToken);
        foreach (var rule in existing) rule.IsActive = false;
        foreach (var item in request.Rules)
        {
            if (!Enum.TryParse<CertificateEligibilityType>(item.RequirementType, true, out var requirementType))
                return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown completion requirement type." });
            if (item.Threshold < 0)
                return BadRequest(new ProblemDetails { Status = 400, Title = "Completion thresholds cannot be negative." });
            var rule = new CertificateEligibilityRule
            {
                Id = Guid.NewGuid(),
                CourseId = courseId,
                RequirementType = requirementType,
                Threshold = item.Threshold,
                IsRequired = item.IsRequired,
                IsActive = item.IsActive
            };
            dbContext.CertificateEligibilityRules.Add(rule);
            dbContext.CourseCompletionRuleHistories.Add(new CourseCompletionRuleHistory
            {
                Id = Guid.NewGuid(),
                CourseId = courseId,
                RequirementType = requirementType.ToString(),
                Threshold = item.Threshold,
                IsRequired = item.IsRequired,
                IsActive = item.IsActive,
                ChangedByUserId = actorUserId,
                ChangeReason = request.Reason
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { courseId, course.CertificateAvailable });
    }

    [HttpGet("eligible-students")]
    public async Task<IActionResult> EligibleStudents([FromQuery] Guid? courseId,
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var enrollments = dbContext.Enrollments.AsNoTracking()
            .Include(e => e.Student).Include(e => e.Course)
            .Where(e => courseIds.Contains(e.CourseId));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            enrollments = enrollments.Where(e =>
                e.Student.FirstName.Contains(term) || e.Student.LastName.Contains(term)
                || e.Student.Email.Contains(term) || e.Course.Title.Contains(term));
        }
        var all = await enrollments.OrderBy(e => e.Student.LastName).ThenBy(e => e.Student.FirstName)
            .ToListAsync(cancellationToken);
        var evaluated = new List<InstructorEligibleStudentDto>();
        foreach (var enrollment in all)
        {
            var evaluation = await eligibility.EvaluateAsync(enrollment.CourseId, enrollment.StudentUserId, cancellationToken);
            var certificate = await dbContext.CourseCertificates.AsNoTracking()
                .SingleOrDefaultAsync(c => c.EnrollmentId == enrollment.Id, cancellationToken);
            var progress = await GetProgressAsync(enrollment.StudentUserId, enrollment.CourseId, cancellationToken);
            evaluated.Add(new InstructorEligibleStudentDto(
                enrollment.Id, enrollment.StudentUserId,
                $"{enrollment.Student.FirstName} {enrollment.Student.LastName}".Trim(),
                enrollment.Student.Email, enrollment.CourseId, enrollment.Course.Title,
                progress, 0m, evaluation.AttendancePercent, enrollment.CompletedAtUtc,
                evaluation.IsEligible ? "Eligible" : "Requirements Incomplete",
                evaluation.OutstandingRequirements,
                certificate?.Status.ToString()));
        }
        var total = evaluated.Count;
        var items = evaluated.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Ok(new { items, total, page, pageSize });
    }

    [HttpPost("evaluate/{courseId:guid}")]
    public async Task<IActionResult> EvaluateCourse(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (!await CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId).Select(e => e.Id).ToListAsync(cancellationToken);
        var evaluated = 0;
        foreach (var enrollmentId in enrollments)
        {
            var enrollment = await dbContext.Enrollments.AsNoTracking()
                .SingleAsync(e => e.Id == enrollmentId, cancellationToken);
            var evaluation = await eligibility.EvaluateAsync(courseId, enrollment.StudentUserId, cancellationToken);
            var progress = await GetProgressAsync(enrollment.StudentUserId, courseId, cancellationToken);
            dbContext.CourseCompletionEvaluations.Add(new CourseCompletionEvaluation
            {
                Id = Guid.NewGuid(),
                EnrollmentId = enrollmentId,
                Status = evaluation.IsEligible ? CompletionEvaluationStatus.Eligible : CompletionEvaluationStatus.RequirementsIncomplete,
                OverallProgressPercent = progress,
                AttendancePercent = evaluation.AttendancePercent,
                OutstandingRequirementsJson = System.Text.Json.JsonSerializer.Serialize(evaluation.OutstandingRequirements),
                SourceDataJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    evaluation.TotalLessons, evaluation.CompletedLessons,
                    evaluation.RequiredAssessments, evaluation.PassedAssessments,
                    evaluation.TotalAssignments, evaluation.CompletedAssignments,
                    evaluation.AttendancePercent
                })
            });
            evaluated++;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { evaluated });
    }

    [HttpPost("issue")]
    public async Task<IActionResult> Issue([FromBody] InstructorIssueCertificateRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        var enrollment = await dbContext.Enrollments.AsNoTracking()
            .Include(e => e.Course).SingleOrDefaultAsync(e => e.Id == request.EnrollmentId, cancellationToken);
        if (enrollment is null) return NotFound();
        if (!await CanManageCourseAsync(profile.Id, enrollment.CourseId, cancellationToken)) return Forbid();
        try
        {
            var result = await issuance.IssueAsync(enrollment.Id, request.TemplateId,
                requireEligibility: true, cancellationToken, actorUserId);
            if (result.Created)
                dbContext.CertificateAuditLogs.Add(new CertificateAuditLog
                {
                    Id = Guid.NewGuid(),
                    CertificateId = result.Certificate.Id,
                    EnrollmentId = enrollment.Id,
                    ActorUserId = actorUserId,
                    Action = "Issued",
                    NewStatus = CertificateStatus.Issued.ToString()
                });
            await dbContext.SaveChangesAsync(cancellationToken);
            return Ok(result.Certificate);
        }
        catch (CertificateEligibilityException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Certificate requirements have not been met.",
                Detail = string.Join(" ", exception.Outstanding)
            });
        }
    }

    [HttpPost("issue/bulk")]
    public async Task<IActionResult> BulkIssue([FromBody] InstructorBulkIssueRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await CanManageCourseAsync(profile.Id, request.CourseId, cancellationToken)) return Forbid();
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == request.CourseId)
            .Select(e => e.Id).ToListAsync(cancellationToken);
        var created = 0;
        var skipped = 0;
        foreach (var enrollmentId in enrollments)
        {
            try
            {
                var result = await issuance.IssueAsync(enrollmentId, request.TemplateId,
                    requireEligibility: true, cancellationToken, actorUserId);
                if (result.Created) created++; else skipped++;
            }
            catch (CertificateEligibilityException)
            {
                skipped++;
            }
        }
        return Ok(new { created, skipped, total = enrollments.Count });
    }

    [HttpPost("{certificateId:guid}/reissue")]
    public async Task<IActionResult> Reissue(Guid certificateId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        var certificate = await dbContext.CourseCertificates.Include(c => c.Enrollment)
            .SingleOrDefaultAsync(c => c.Id == certificateId, cancellationToken);
        if (certificate is null) return NotFound();
        if (!await CanManageCourseAsync(profile.Id, certificate.Enrollment.CourseId, cancellationToken)) return Forbid();
        await issuance.ReissueAsync(certificateId, cancellationToken);
        dbContext.CertificateAuditLogs.Add(new CertificateAuditLog
        {
            Id = Guid.NewGuid(),
            CertificateId = certificateId,
            EnrollmentId = certificate.EnrollmentId,
            ActorUserId = actorUserId,
            Action = "Reissued",
            PreviousStatus = certificate.Status.ToString(),
            NewStatus = CertificateStatus.Issued.ToString()
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        var updated = await dbContext.CourseCertificates.AsNoTracking()
            .SingleAsync(c => c.Id == certificateId, cancellationToken);
        return Ok(updated);
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        var certificates = dbContext.CourseCertificates.AsNoTracking()
            .Where(c => courseIds.Contains(c.Enrollment.CourseId));
        var now = DateTimeOffset.UtcNow;
        var monthly = await certificates
            .Where(c => c.IssuedAtUtc >= now.AddMonths(-11))
            .GroupBy(c => new { c.IssuedAtUtc.Year, c.IssuedAtUtc.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var byCourse = await certificates
            .GroupBy(c => c.CourseTitle)
            .Select(g => new { CourseTitle = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync(cancellationToken);
        var achievements = await dbContext.StudentAchievements.AsNoTracking()
            .Where(a => a.CourseId != null && courseIds.Contains(a.CourseId.Value) && !a.IsRevoked)
            .CountAsync(cancellationToken);
        return Ok(new
        {
            total = await certificates.CountAsync(cancellationToken),
            issued = await certificates.CountAsync(c => c.Status == CertificateStatus.Issued, cancellationToken),
            revoked = await certificates.CountAsync(c => c.Status == CertificateStatus.Revoked, cancellationToken),
            reissued = await certificates.CountAsync(c => c.IsReissued, cancellationToken),
            achievements,
            monthly,
            byCourse
        });
    }

    [HttpGet("achievements")]
    public async Task<IActionResult> Achievements(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        var items = await dbContext.StudentAchievements.AsNoTracking()
            .Include(a => a.Achievement).Include(a => a.Student)
            .Where(a => a.CourseId != null && courseIds.Contains(a.CourseId.Value))
            .OrderByDescending(a => a.EarnedAtUtc)
            .Select(a => new
            {
                a.Id, a.StudentUserId, StudentName = a.Student.FirstName + " " + a.Student.LastName,
                a.CourseId, a.AchievementId, a.Achievement.Title,
                a.Achievement.Description, a.EarnedAtUtc, a.AwardReason,
                a.IsRevoked, a.RevokedAtUtc
            })
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("registry")]
    public async Task<IActionResult> Registry([FromQuery] Guid? courseId,
        [FromQuery] CertificateStatus? status, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var query = dbContext.CourseCertificates.AsNoTracking()
            .Include(c => c.Enrollment).ThenInclude(e => e.Course)
            .Include(c => c.Enrollment).ThenInclude(e => e.Student)
            .Include(c => c.Template)
            .Where(c => courseIds.Contains(c.Enrollment.CourseId));
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.CertificateNumber.Contains(term)
                || c.RecipientName.Contains(term) || c.CourseTitle.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(c => c.IssuedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new
            {
                c.Id, c.EnrollmentId, c.CertificateNumber, c.RecipientName,
                c.CourseTitle, c.IssuedAtUtc, c.CompletionDateUtc,
                c.CertificateType, c.LearningHours, c.Status,
                c.VerificationCount, c.LastVerifiedAtUtc,
                templateName = c.Template != null ? c.Template.Name : null,
                c.TemplateId, c.IsReissued
            }).ToListAsync(cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("registry/{certificateId:guid}/pdf")]
    public async Task<IActionResult> Download(Guid certificateId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var certificate = await dbContext.CourseCertificates.AsNoTracking()
            .Include(c => c.Template).Include(c => c.Enrollment)
            .SingleOrDefaultAsync(c => c.Id == certificateId, cancellationToken);
        if (certificate is null) return NotFound();
        if (!await CanManageCourseAsync(profile.Id, certificate.Enrollment.CourseId, cancellationToken)) return Forbid();
        var pdfBytes = pdf.Generate(certificate, certificate.Template);
        return File(pdfBytes, "application/pdf", $"certificate-{certificate.CertificateNumber}.pdf");
    }

    [HttpPost("{certificateId:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid certificateId,
        [FromBody] CertificateRevokeRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        var certificate = await dbContext.CourseCertificates.Include(c => c.Enrollment)
            .SingleOrDefaultAsync(c => c.Id == certificateId, cancellationToken);
        if (certificate is null) return NotFound();
        if (!await CanManageCourseAsync(profile.Id, certificate.Enrollment.CourseId, cancellationToken)) return Forbid();
        if (certificate.Status == CertificateStatus.Revoked) return Ok(certificate);
        var previous = certificate.Status.ToString();
        certificate.Status = CertificateStatus.Revoked;
        certificate.RevokedAtUtc = DateTimeOffset.UtcNow;
        certificate.RevocationReason = string.IsNullOrWhiteSpace(request.Reason)
            ? "Revoked by instructor"
            : request.Reason.Trim();
        certificate.RevokedByUserId = actorUserId;
        certificate.UpdatedAtUtc = DateTimeOffset.UtcNow;
        dbContext.CertificateAuditLogs.Add(new CertificateAuditLog
        {
            Id = Guid.NewGuid(), CertificateId = certificateId,
            EnrollmentId = certificate.EnrollmentId, ActorUserId = actorUserId,
            Action = "Revoked", PreviousStatus = previous,
            NewStatus = CertificateStatus.Revoked.ToString(),
            Reason = certificate.RevocationReason
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(certificate);
    }

    [HttpPost("reports/export")]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        var certificates = await dbContext.CourseCertificates.AsNoTracking()
            .Include(c => c.Enrollment)
            .Where(c => courseIds.Contains(c.Enrollment.CourseId))
            .OrderByDescending(c => c.IssuedAtUtc).ToListAsync(cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("CertificateNumber,RecipientName,CourseTitle,IssuedAtUtc,Status,CertificateType");
        foreach (var certificate in certificates)
        {
            builder.AppendLine(string.Join(',',
                Escape(certificate.CertificateNumber),
                Escape(certificate.RecipientName),
                Escape(certificate.CourseTitle),
                Escape(certificate.IssuedAtUtc.ToString("O")),
                Escape(certificate.Status.ToString()),
                Escape(certificate.CertificateType.ToString())));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
        return File(bytes, "text/csv", $"certificates-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private async Task<List<Guid>> GetCourseIdsAsync(Guid profileId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profileId)
            .Select(a => a.CourseId).Distinct().ToListAsync(cancellationToken);
    }

    private async Task<bool> CanManageCourseAsync(Guid profileId, Guid courseId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .AnyAsync(a => a.InstructorProfileId == profileId && a.CourseId == courseId
                && a.CanManageContent, cancellationToken);
    }

    private async Task<int> CountEligibleAsync(Guid profileId, IReadOnlyCollection<Guid> courseIds,
        CancellationToken cancellationToken)
    {
        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId)).Select(e => new { e.Id, e.CourseId, e.StudentUserId })
            .ToListAsync(cancellationToken);
        var count = 0;
        foreach (var enrollment in enrollments)
        {
            var evaluation = await eligibility.EvaluateAsync(enrollment.CourseId, enrollment.StudentUserId, cancellationToken);
            if (evaluation.IsEligible
                && !await dbContext.CourseCertificates.AnyAsync(c => c.EnrollmentId == enrollment.Id, cancellationToken))
                count++;
        }
        return count;
    }

    private async Task<decimal> GetProgressAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var lessonIds = await dbContext.CourseLessons.AsNoTracking()
            .Where(l => l.Section.CourseId == courseId).Select(l => l.Id).ToListAsync(cancellationToken);
        if (lessonIds.Count == 0) return 0m;
        var completed = await dbContext.LessonProgress.AsNoTracking()
            .CountAsync(p => p.StudentUserId == studentId && lessonIds.Contains(p.LessonId)
                && (p.CompletedAtUtc != null || p.WatchedPercent >= 100), cancellationToken);
        return Math.Round(completed * 100m / lessonIds.Count, 1);
    }

    private async Task<InstructorProfile?> GetProfileAsync(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId)
            ? await profiles.GetByUserIdAsync(userId, cancellationToken)
            : null;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string Escape(string value)
    {
        if (value.IndexOfAny([',', '"', '\r', '\n']) < 0) return value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    public sealed record CompletionRuleItem(string RequirementType, decimal Threshold, bool IsRequired, bool IsActive);
    public sealed record UpdateCompletionRulesRequest(bool CertificateAvailable, string? Reason,
        IReadOnlyList<CompletionRuleItem> Rules);
    public sealed record InstructorIssueCertificateRequest(Guid EnrollmentId, Guid? TemplateId);
    public sealed record InstructorBulkIssueRequest(Guid CourseId, Guid? TemplateId);
    public sealed record CertificateRevokeRequest(string? Reason);
    public sealed record InstructorEligibleStudentDto(Guid EnrollmentId, Guid StudentUserId,
        string StudentName, string Email, Guid CourseId, string CourseTitle,
        decimal ProgressPercent, decimal FinalScorePercent, decimal? AttendancePercent,
        DateTimeOffset? CompletionDateUtc, string EligibilityStatus,
        IReadOnlyList<string> MissingRequirements, string? CertificateStatus);
}
