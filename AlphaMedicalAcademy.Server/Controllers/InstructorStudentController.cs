using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/students")]
[Route("api/v1/instructor/courses/students")]
[Authorize(Policy = "enrollments.view")]
public sealed class InstructorStudentController(
    InstructorStudentService students,
    InstructorProfileService profiles,
    IEnrollmentService enrollmentService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        Guid courseId,
        [FromQuery] EnrollmentStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var filter = new InstructorStudentFilter(status, search, page, pageSize);
        var items = await students.GetEnrolledStudentsAsync(profile.Id, courseId, filter, cancellationToken);
        var total = await students.CountEnrolledStudentsAsync(profile.Id, courseId, filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetAllCoursesSummary(CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var summary = await students.GetAllCourseStudentsSummaryAsync(profile.Id, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("{studentId:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var detail = await students.GetStudentDetailAsync(profile.Id, courseId, studentId, cancellationToken);
        return detail is null ? NotFound() : Ok(detail);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        return Ok(await students.GetDashboardAsync(profile.Id, courseId, cancellationToken));
    }

    [HttpGet("{studentId:guid}/notes")]
    public async Task<IActionResult> Notes(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        return Ok(await students.GetNotesAsync(profile.Id, courseId, studentId, cancellationToken));
    }

    [HttpPost("{studentId:guid}/notes")]
    public async Task<IActionResult> CreateNote(Guid courseId, Guid studentId, [FromBody] CreateStudentNoteRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Title and content are required." });
        var note = await students.CreateNoteAsync(profile.Id, actorUserId, courseId, studentId, request, cancellationToken);
        return Ok(note);
    }

    [HttpDelete("{studentId:guid}/notes/{noteId:guid}")]
    public async Task<IActionResult> ArchiveNote(Guid courseId, Guid studentId, Guid noteId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        return await students.ArchiveNoteAsync(profile.Id, actorUserId, courseId, studentId, noteId, cancellationToken)
            ? NoContent()
            : NotFound();
    }

    [HttpGet("{studentId:guid}/follow-ups")]
    public async Task<IActionResult> FollowUps(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        return Ok(await students.GetFollowUpsAsync(profile.Id, courseId, studentId, cancellationToken));
    }

    [HttpPost("{studentId:guid}/follow-ups")]
    public async Task<IActionResult> CreateFollowUp(Guid courseId, Guid studentId, [FromBody] CreateStudentFollowUpRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Title is required." });
        return Ok(await students.CreateFollowUpAsync(profile.Id, actorUserId, courseId, studentId, request, cancellationToken));
    }

    [HttpPost("follow-ups/{taskId:guid}/complete")]
    public async Task<IActionResult> CompleteFollowUp(Guid courseId, Guid taskId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var task = await students.CompleteFollowUpAsync(profile.Id, courseId, taskId, cancellationToken);
        return task is null ? NotFound() : Ok(task);
    }

    [HttpGet("at-risk")]
    [HttpGet("{studentId:guid}/risk-indicators")]
    public async Task<IActionResult> RiskIndicators(Guid courseId, Guid? studentId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        return Ok(await students.GetRiskIndicatorsAsync(profile.Id, courseId, studentId, cancellationToken));
    }

    [HttpPost("risk-indicators/recalculate")]
    public async Task<IActionResult> RecalculateRisk(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        return Ok(await students.RecalculateRiskIndicatorsAsync(profile.Id, courseId, cancellationToken));
    }

    [HttpPost("risk-indicators/{indicatorId:guid}/review")]
    public async Task<IActionResult> ReviewRisk(Guid courseId, Guid indicatorId, [FromBody] RiskReviewRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        var result = await students.ReviewRiskAsync(profile.Id, actorUserId, courseId, indicatorId, request.Resolve, request.Note, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{studentId:guid}/timeline")]
    public async Task<IActionResult> Timeline(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        return Ok(await students.GetSupportTimelineAsync(profile.Id, courseId, studentId, cancellationToken));
    }

    [HttpPost("{studentId:guid}/enrollments/{enrollmentId:guid}/suspend")]
    public async Task<IActionResult> SuspendEnrollment(Guid courseId, Guid studentId, Guid enrollmentId, [FromBody] EnrollmentActionRequest request, CancellationToken cancellationToken)
        => await TransitionEnrollment(courseId, studentId, enrollmentId, EnrollmentStatus.Suspended, request.Reason, cancellationToken);

    [HttpPost("{studentId:guid}/enrollments/{enrollmentId:guid}/restore")]
    public async Task<IActionResult> RestoreEnrollment(Guid courseId, Guid studentId, Guid enrollmentId, [FromBody] EnrollmentActionRequest request, CancellationToken cancellationToken)
        => await TransitionEnrollment(courseId, studentId, enrollmentId, EnrollmentStatus.Active, request.Reason, cancellationToken);

    [HttpPost("{studentId:guid}/enrollments/{enrollmentId:guid}/withdraw")]
    public async Task<IActionResult> WithdrawEnrollment(Guid courseId, Guid studentId, Guid enrollmentId, [FromBody] EnrollmentActionRequest request, CancellationToken cancellationToken)
        => await TransitionEnrollment(courseId, studentId, enrollmentId, EnrollmentStatus.Cancelled, request.Reason, cancellationToken);

    [HttpGet("export")]
    public async Task<IActionResult> Export(
        Guid courseId,
        [FromQuery] EnrollmentStatus? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var filter = new InstructorStudentFilter(status, search, 1, int.MaxValue);
        var items = await students.GetEnrolledStudentsAsync(profile.Id, courseId, filter, cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("StudentId,StudentName,StudentEmail,EnrollmentDate,EnrollmentStatus,ProgressPercent,CompletedLessons,TotalLessons,AverageGrade,LastActivityAt");
        foreach (var item in items)
        {
            builder.AppendLine(string.Join(',',
                Escape(item.StudentId.ToString()),
                Escape(item.StudentName),
                Escape(item.StudentEmail),
                Escape(item.EnrollmentDate.ToString("O")),
                Escape(item.EnrollmentStatus.ToString()),
                Escape(item.ProgressPercent.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                Escape(item.CompletedLessons.ToString()),
                Escape(item.TotalLessons.ToString()),
                Escape(item.AverageGrade?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty),
                Escape(item.LastActivityAt?.ToString("O") ?? string.Empty)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
        return File(bytes, "text/csv", $"students-{courseId}-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));
        return await profiles.GetByUserIdAsync(userId, cancellationToken);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private async Task<IActionResult> TransitionEnrollment(
        Guid courseId,
        Guid studentId,
        Guid enrollmentId,
        EnrollmentStatus target,
        string? reason,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(reason))
            return BadRequest(new ProblemDetails { Status = 400, Title = "A reason is required for enrollment actions." });
        try
        {
            var enrollment = await students.TransitionEnrollmentAsync(
                profile.Id, actorUserId, courseId, studentId, enrollmentId, target, reason, cancellationToken);
            return enrollment is null ? NotFound() : Ok(enrollment);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny([',', '"', '\r', '\n']) < 0) return value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    public sealed record RiskReviewRequest(bool Resolve, string? Note);
    public sealed record EnrollmentActionRequest(string? Reason);
}