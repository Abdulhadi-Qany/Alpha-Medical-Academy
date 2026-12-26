using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Data.StudyPlanner;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers.StudyPlanner;

[ApiController]
[Route("api/v1/student/clinical-cases")]
[Authorize]
public sealed class ClinicalCasesController(ApplicationDbContext dbContext, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetCases(
        [FromQuery] CaseStatus? status,
        [FromQuery] CaseSpecialty? specialty,
        [FromQuery] Guid? courseId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var query = dbContext.ClinicalCases.AsNoTracking()
            .Where(c => c.StudentUserId == studentId);

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        if (specialty.HasValue)
            query = query.Where(c => c.Specialty == specialty.Value);

        if (courseId.HasValue)
            query = query.Where(c => c.CourseId == courseId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(c => c.Title.ToLower().Contains(term)
                || c.ChiefComplaint.ToLower().Contains(term)
                || c.Assessment.ToLower().Contains(term)
                || c.Tags.ToLower().Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var cases = await query
            .Include(c => c.Course)
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ClinicalCaseListResponse(
                c.Id,
                c.Title,
                c.PatientInitials,
                c.PatientAge,
                c.PatientGender,
                c.Specialty.ToString(),
                c.ChiefComplaint,
                c.Status.ToString(),
                c.CourseId,
                c.Course != null ? c.Course.Title : null,
                c.IsAnonymized,
                c.AllowPeerReview,
                c.ViewCount,
                c.CreatedAtUtc,
                c.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<ClinicalCaseListResponse>(cases, total, page, pageSize));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCase(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var caseEntity = await dbContext.ClinicalCases.AsNoTracking()
            .Where(c => c.Id == id && c.StudentUserId == studentId)
            .Include(c => c.Course)
            .Include(c => c.Attachments)
            .Include(c => c.Comments.OrderByDescending(co => co.CreatedAtUtc))
                .ThenInclude(co => co.Author)
            .Select(c => new ClinicalCaseDetailResponse(
                c.Id,
                c.Title,
                c.PatientInitials,
                c.PatientAge,
                c.PatientGender,
                c.Specialty.ToString(),
                c.ChiefComplaint,
                c.HistoryOfPresentIllness,
                c.PastMedicalHistory,
                c.Medications,
                c.Allergies,
                c.FamilyHistory,
                c.SocialHistory,
                c.ReviewOfSystems,
                c.PhysicalExamination,
                c.Assessment,
                c.DifferentialDiagnosis,
                c.Plan,
                c.FollowUp,
                c.Reflection,
                c.Tags,
                c.Status.ToString(),
                c.CourseId,
                c.Course != null ? c.Course.Title : null,
                c.IsAnonymized,
                c.AllowPeerReview,
                c.ViewCount,
                c.SubmittedAtUtc,
                c.ReviewedByUserId,
                c.ReviewedAtUtc,
                c.ReviewerComments,
                c.CreatedAtUtc,
                c.UpdatedAtUtc,
                c.Attachments.Select(a => new ClinicalCaseAttachmentResponse(
                    a.Id,
                    a.FileName,
                    a.ContentType,
                    a.FileSizeBytes,
                    a.StoragePath,
                    a.Description,
                    a.UploadedAtUtc)).ToList(),
                c.Comments.Select(co => new ClinicalCaseCommentResponse(
                    co.Id,
                    co.AuthorUserId,
                    co.Author != null ? $"{co.Author.FirstName} {co.Author.LastName}" : "Unknown",
                    co.Content,
                    co.IsInstructorFeedback,
                    co.CreatedAtUtc)).ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (caseEntity is null) return NotFound();
        return Ok(caseEntity);
    }

    [HttpPost]
    public async Task<IActionResult> CreateCase([FromBody] CreateClinicalCaseRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest(new { error = "Title is required." });
        if (string.IsNullOrWhiteSpace(request.PatientInitials)) return BadRequest(new { error = "Patient initials are required." });
        if (!Enum.TryParse<CaseSpecialty>(request.Specialty ?? "Other", true, out var specialty)) specialty = CaseSpecialty.Other;

        var clinicalCase = new ClinicalCase
        {
            StudentUserId = studentId,
            CourseId = request.CourseId,
            Title = request.Title.Trim(),
            PatientInitials = request.PatientInitials.Trim().ToUpperInvariant(),
            PatientAge = request.PatientAge,
            PatientGender = request.PatientGender?.Trim() ?? "",
            Specialty = specialty,
            ChiefComplaint = request.ChiefComplaint?.Trim() ?? "",
            HistoryOfPresentIllness = request.HistoryOfPresentIllness?.Trim() ?? "",
            PastMedicalHistory = request.PastMedicalHistory?.Trim() ?? "",
            Medications = request.Medications?.Trim() ?? "",
            Allergies = request.Allergies?.Trim() ?? "",
            FamilyHistory = request.FamilyHistory?.Trim() ?? "",
            SocialHistory = request.SocialHistory?.Trim() ?? "",
            ReviewOfSystems = request.ReviewOfSystems?.Trim() ?? "",
            PhysicalExamination = request.PhysicalExamination?.Trim() ?? "",
            Assessment = request.Assessment?.Trim() ?? "",
            DifferentialDiagnosis = request.DifferentialDiagnosis?.Trim() ?? "",
            Plan = request.Plan?.Trim() ?? "",
            FollowUp = request.FollowUp?.Trim() ?? "",
            Reflection = request.Reflection?.Trim() ?? "",
            Tags = request.Tags?.Trim() ?? "",
            IsAnonymized = request.IsAnonymized,
            AllowPeerReview = request.AllowPeerReview,
            Status = CaseStatus.Draft
        };

        dbContext.ClinicalCases.Add(clinicalCase);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new ClinicalCaseListResponse(
            clinicalCase.Id,
            clinicalCase.Title,
            clinicalCase.PatientInitials,
            clinicalCase.PatientAge,
            clinicalCase.PatientGender,
            clinicalCase.Specialty.ToString(),
            clinicalCase.ChiefComplaint,
            clinicalCase.Status.ToString(),
            clinicalCase.CourseId,
            null,
            clinicalCase.IsAnonymized,
            clinicalCase.AllowPeerReview,
            0,
            clinicalCase.CreatedAtUtc,
            clinicalCase.UpdatedAtUtc);

        return CreatedAtAction(nameof(GetCase), new { id = clinicalCase.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCase(Guid id, [FromBody] UpdateClinicalCaseRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var clinicalCase = await dbContext.ClinicalCases.FirstOrDefaultAsync(c => c.Id == id && c.StudentUserId == studentId, cancellationToken);
        if (clinicalCase is null) return NotFound();

        if (clinicalCase.Status != CaseStatus.Draft && clinicalCase.Status != CaseStatus.Rejected)
            return BadRequest(new { error = "Only draft or rejected cases can be edited." });

        if (!string.IsNullOrWhiteSpace(request.Title))
            clinicalCase.Title = request.Title.Trim();

        if (!string.IsNullOrWhiteSpace(request.PatientInitials))
            clinicalCase.PatientInitials = request.PatientInitials.Trim().ToUpperInvariant();

        if (request.PatientAge.HasValue)
            clinicalCase.PatientAge = request.PatientAge.Value;

        if (!string.IsNullOrWhiteSpace(request.PatientGender))
            clinicalCase.PatientGender = request.PatientGender.Trim();

        if (!string.IsNullOrWhiteSpace(request.Specialty) && Enum.TryParse<CaseSpecialty>(request.Specialty, true, out var specialty))
            clinicalCase.Specialty = specialty;

        if (request.ChiefComplaint != null)
            clinicalCase.ChiefComplaint = request.ChiefComplaint.Trim();

        if (request.HistoryOfPresentIllness != null)
            clinicalCase.HistoryOfPresentIllness = request.HistoryOfPresentIllness.Trim();

        if (request.PastMedicalHistory != null)
            clinicalCase.PastMedicalHistory = request.PastMedicalHistory.Trim();

        if (request.Medications != null)
            clinicalCase.Medications = request.Medications.Trim();

        if (request.Allergies != null)
            clinicalCase.Allergies = request.Allergies.Trim();

        if (request.FamilyHistory != null)
            clinicalCase.FamilyHistory = request.FamilyHistory.Trim();

        if (request.SocialHistory != null)
            clinicalCase.SocialHistory = request.SocialHistory.Trim();

        if (request.ReviewOfSystems != null)
            clinicalCase.ReviewOfSystems = request.ReviewOfSystems.Trim();

        if (request.PhysicalExamination != null)
            clinicalCase.PhysicalExamination = request.PhysicalExamination.Trim();

        if (request.Assessment != null)
            clinicalCase.Assessment = request.Assessment.Trim();

        if (request.DifferentialDiagnosis != null)
            clinicalCase.DifferentialDiagnosis = request.DifferentialDiagnosis.Trim();

        if (request.Plan != null)
            clinicalCase.Plan = request.Plan.Trim();

        if (request.FollowUp != null)
            clinicalCase.FollowUp = request.FollowUp.Trim();

        if (request.Reflection != null)
            clinicalCase.Reflection = request.Reflection.Trim();

        if (request.Tags != null)
            clinicalCase.Tags = request.Tags.Trim();

        if (request.CourseId.HasValue)
            clinicalCase.CourseId = request.CourseId.Value;

        if (request.IsAnonymized.HasValue)
            clinicalCase.IsAnonymized = request.IsAnonymized.Value;

        if (request.AllowPeerReview.HasValue)
            clinicalCase.AllowPeerReview = request.AllowPeerReview.Value;

        clinicalCase.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = await dbContext.ClinicalCases.AsNoTracking()
            .Where(c => c.Id == id)
            .Include(c => c.Course)
            .Select(c => new ClinicalCaseListResponse(
                c.Id,
                c.Title,
                c.PatientInitials,
                c.PatientAge,
                c.PatientGender,
                c.Specialty.ToString(),
                c.ChiefComplaint,
                c.Status.ToString(),
                c.CourseId,
                c.Course != null ? c.Course.Title : null,
                c.IsAnonymized,
                c.AllowPeerReview,
                c.ViewCount,
                c.CreatedAtUtc,
                c.UpdatedAtUtc))
            .FirstAsync(cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCase(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var clinicalCase = await dbContext.ClinicalCases.FirstOrDefaultAsync(c => c.Id == id && c.StudentUserId == studentId, cancellationToken);
        if (clinicalCase is null) return NotFound();

        if (clinicalCase.Status == CaseStatus.Approved || clinicalCase.Status == CaseStatus.Published)
            return BadRequest(new { error = "Approved or published cases cannot be deleted." });

        dbContext.ClinicalCases.Remove(clinicalCase);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> SubmitCase(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var clinicalCase = await dbContext.ClinicalCases.FirstOrDefaultAsync(c => c.Id == id && c.StudentUserId == studentId, cancellationToken);
        if (clinicalCase is null) return NotFound();

        if (clinicalCase.Status != CaseStatus.Draft)
            return BadRequest(new { error = "Only draft cases can be submitted." });

        // Validate required SOAP fields
        if (string.IsNullOrWhiteSpace(clinicalCase.ChiefComplaint))
            return BadRequest(new { error = "Chief complaint is required for submission." });
        if (string.IsNullOrWhiteSpace(clinicalCase.HistoryOfPresentIllness))
            return BadRequest(new { error = "History of present illness is required for submission." });
        if (string.IsNullOrWhiteSpace(clinicalCase.PhysicalExamination))
            return BadRequest(new { error = "Physical examination is required for submission." });
        if (string.IsNullOrWhiteSpace(clinicalCase.Assessment))
            return BadRequest(new { error = "Assessment is required for submission." });
        if (string.IsNullOrWhiteSpace(clinicalCase.Plan))
            return BadRequest(new { error = "Plan is required for submission." });

        clinicalCase.Status = CaseStatus.Submitted;
        clinicalCase.SubmittedAtUtc = DateTimeOffset.UtcNow;
        clinicalCase.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Case submitted for review.", status = clinicalCase.Status.ToString() });
    }

    [HttpPost("{id:guid}/comments")]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddCommentRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var clinicalCase = await dbContext.ClinicalCases.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (clinicalCase is null) return NotFound();

        // Check if user can comment (author, instructor, or peer review enabled)
        var isAuthor = clinicalCase.StudentUserId == studentId;
        var isInstructor = User.IsInRole("Instructor") || User.IsInRole("SuperAdministrator");
        var canComment = isAuthor || isInstructor || clinicalCase.AllowPeerReview;

        if (!canComment) return Forbid();

        var comment = new ClinicalCaseComment
        {
            ClinicalCaseId = id,
            AuthorUserId = studentId,
            Content = request.Content.Trim(),
            IsInstructorFeedback = isInstructor
        };

        dbContext.ClinicalCaseComments.Add(comment);
        clinicalCase.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var author = await dbContext.Users.FirstAsync(u => u.Id == studentId, cancellationToken);

        var response = new ClinicalCaseCommentResponse(
            comment.Id,
            comment.AuthorUserId,
            $"{author.FirstName} {author.LastName}",
            comment.Content,
            comment.IsInstructorFeedback,
            comment.CreatedAtUtc);

        return CreatedAtAction(nameof(GetCase), new { id }, response);
    }

    [HttpGet("specialties")]
    public IActionResult GetSpecialties()
    {
        var specialties = Enum.GetValues<CaseSpecialty>()
            .Select(s => new { value = s.ToString(), label = GetSpecialtyLabel(s) })
            .ToList();
        return Ok(specialties);
    }

    [HttpGet("statuses")]
    public IActionResult GetStatuses()
    {
        var statuses = Enum.GetValues<CaseStatus>()
            .Select(s => new { value = s.ToString(), label = GetStatusLabel(s) })
            .ToList();
        return Ok(statuses);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var cases = await dbContext.ClinicalCases
            .Where(c => c.StudentUserId == studentId)
            .ToListAsync(cancellationToken);

        var stats = new
        {
            total = cases.Count,
            draft = cases.Count(c => c.Status == CaseStatus.Draft),
            submitted = cases.Count(c => c.Status == CaseStatus.Submitted),
            underReview = cases.Count(c => c.Status == CaseStatus.UnderReview),
            approved = cases.Count(c => c.Status == CaseStatus.Approved),
            rejected = cases.Count(c => c.Status == CaseStatus.Rejected),
            published = cases.Count(c => c.Status == CaseStatus.Published),
            bySpecialty = cases
                .GroupBy(c => c.Specialty.ToString())
                .ToDictionary(g => g.Key, g => g.Count()),
            totalViews = cases.Sum(c => c.ViewCount)
        };

        return Ok(stats);
    }

    private static string GetSpecialtyLabel(CaseSpecialty specialty) => specialty switch
    {
        CaseSpecialty.InternalMedicine => "Internal Medicine",
        CaseSpecialty.Surgery => "Surgery",
        CaseSpecialty.Pediatrics => "Pediatrics",
        CaseSpecialty.ObstetricsGynecology => "Obstetrics & Gynecology",
        CaseSpecialty.Psychiatry => "Psychiatry",
        CaseSpecialty.EmergencyMedicine => "Emergency Medicine",
        CaseSpecialty.Cardiology => "Cardiology",
        CaseSpecialty.Neurology => "Neurology",
        CaseSpecialty.Oncology => "Oncology",
        CaseSpecialty.Radiology => "Radiology",
        CaseSpecialty.Pathology => "Pathology",
        CaseSpecialty.Anesthesiology => "Anesthesiology",
        CaseSpecialty.Dermatology => "Dermatology",
        CaseSpecialty.Orthopedics => "Orthopedics",
        CaseSpecialty.Ophthalmology => "Ophthalmology",
        CaseSpecialty.ENT => "ENT",
        CaseSpecialty.Urology => "Urology",
        CaseSpecialty.Other => "Other",
        _ => specialty.ToString()
    };

    private static string GetStatusLabel(CaseStatus status) => status switch
    {
        CaseStatus.Draft => "Draft",
        CaseStatus.Submitted => "Submitted",
        CaseStatus.UnderReview => "Under Review",
        CaseStatus.Approved => "Approved",
        CaseStatus.Rejected => "Rejected",
        CaseStatus.Published => "Published",
        _ => status.ToString()
    };
}

public sealed record ClinicalCaseListResponse(
    Guid Id,
    string Title,
    string PatientInitials,
    int PatientAge,
    string PatientGender,
    string Specialty,
    string ChiefComplaint,
    string Status,
    Guid? CourseId,
    string? CourseTitle,
    bool IsAnonymized,
    bool AllowPeerReview,
    int ViewCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record ClinicalCaseDetailResponse(
    Guid Id,
    string Title,
    string PatientInitials,
    int PatientAge,
    string PatientGender,
    string Specialty,
    string ChiefComplaint,
    string HistoryOfPresentIllness,
    string PastMedicalHistory,
    string Medications,
    string Allergies,
    string FamilyHistory,
    string SocialHistory,
    string ReviewOfSystems,
    string PhysicalExamination,
    string Assessment,
    string DifferentialDiagnosis,
    string Plan,
    string FollowUp,
    string Reflection,
    string Tags,
    string Status,
    Guid? CourseId,
    string? CourseTitle,
    bool IsAnonymized,
    bool AllowPeerReview,
    int ViewCount,
    DateTimeOffset? SubmittedAtUtc,
    Guid? ReviewedByUserId,
    DateTimeOffset? ReviewedAtUtc,
    string ReviewerComments,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<ClinicalCaseAttachmentResponse> Attachments,
    IReadOnlyList<ClinicalCaseCommentResponse> Comments);

public sealed record ClinicalCaseAttachmentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string StoragePath,
    string Description,
    DateTimeOffset UploadedAtUtc);

public sealed record ClinicalCaseCommentResponse(
    Guid Id,
    Guid AuthorUserId,
    string AuthorName,
    string Content,
    bool IsInstructorFeedback,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateClinicalCaseRequest(
    string Title,
    string PatientInitials,
    int PatientAge,
    string PatientGender,
    string Specialty,
    string ChiefComplaint,
    string HistoryOfPresentIllness,
    string PastMedicalHistory,
    string Medications,
    string Allergies,
    string FamilyHistory,
    string SocialHistory,
    string ReviewOfSystems,
    string PhysicalExamination,
    string Assessment,
    string DifferentialDiagnosis,
    string Plan,
    string FollowUp,
    string Reflection,
    string Tags,
    Guid? CourseId,
    bool IsAnonymized = true,
    bool AllowPeerReview = false);

public sealed record UpdateClinicalCaseRequest(
    string? Title,
    string? PatientInitials,
    int? PatientAge,
    string? PatientGender,
    string? Specialty,
    string? ChiefComplaint,
    string? HistoryOfPresentIllness,
    string? PastMedicalHistory,
    string? Medications,
    string? Allergies,
    string? FamilyHistory,
    string? SocialHistory,
    string? ReviewOfSystems,
    string? PhysicalExamination,
    string? Assessment,
    string? DifferentialDiagnosis,
    string? Plan,
    string? FollowUp,
    string? Reflection,
    string? Tags,
    Guid? CourseId,
    bool? IsAnonymized,
    bool? AllowPeerReview);

public sealed record AddCommentRequest(string Content);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(Total / (double)PageSize);
}