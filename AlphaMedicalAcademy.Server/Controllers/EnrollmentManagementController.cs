using System.Globalization;
using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/enrollments")]
[Authorize(Roles = "SuperAdministrator,Administrator,AcademicManager")]
public sealed class EnrollmentManagementController(
    ApplicationDbContext dbContext,
    IEnrollmentService enrollmentService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? method,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? studentId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] string? sort = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = BuildQuery(search, status, method, courseId, studentId, from, to);
        var totalCount = await query.CountAsync(cancellationToken);

        query = sort switch
        {
            "oldest" => query.OrderBy(item => item.EnrolledAtUtc),
            "student" => query.OrderBy(item => item.StudentName),
            "course" => query.OrderBy(item => item.CourseTitle),
            _ => query.OrderByDescending(item => item.EnrolledAtUtc),
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedEnrollmentsResponse(items, page, pageSize, totalCount));
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? method,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? studentId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(search, status, method, courseId, studentId, from, to)
            .OrderByDescending(item => item.EnrolledAtUtc);

        var rows = await query.ToListAsync(cancellationToken);

        var builder = new StringBuilder();
        builder.AppendLine("EnrollmentId,StudentName,StudentEmail,CourseTitle,Status,Method,EnrolledAtUtc,ExpiresAtUtc,AmountPaid,Currency");
        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(',',
                Escape(row.Id.ToString()),
                Escape(row.StudentName),
                Escape(row.StudentEmail),
                Escape(row.CourseTitle),
                Escape(row.Status),
                Escape(row.Method),
                Escape(row.EnrolledAtUtc.ToString("o", CultureInfo.InvariantCulture)),
                Escape(row.ExpiresAtUtc?.ToString("o", CultureInfo.InvariantCulture) ?? string.Empty),
                Escape(row.AmountPaid.ToString(CultureInfo.InvariantCulture)),
                Escape(row.Currency)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
        return File(bytes, "text/csv", $"enrollments-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var enrollment = await BuildQuery(null, null, null, null, null, null, null)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (enrollment is null) return NotFound();

        var history = await dbContext.EnrollmentStatusHistories.AsNoTracking()
            .Where(entry => entry.EnrollmentId == id)
            .OrderBy(entry => entry.ChangedAtUtc)
            .Select(entry => new EnrollmentHistoryEntryResponse(
                entry.Id,
                entry.FromStatus == null ? null : entry.FromStatus.ToString(),
                entry.ToStatus.ToString(),
                entry.ChangedByUserId,
                entry.ChangedAtUtc,
                entry.Note))
            .ToListAsync(cancellationToken);

        return Ok(new { Enrollment = enrollment, History = history });
    }

    [HttpPost("{id:guid}/approve")]
    public Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken) =>
        Transition(id, EnrollmentStatus.Active, "Approved", cancellationToken);

    [HttpPost("{id:guid}/cancel")]
    public Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        Transition(id, EnrollmentStatus.Cancelled, "Cancelled", cancellationToken);

    [HttpPost("{id:guid}/suspend")]
    public Task<IActionResult> Suspend(Guid id, CancellationToken cancellationToken) =>
        Transition(id, EnrollmentStatus.Suspended, "Suspended", cancellationToken);

    [HttpPost("{id:guid}/reactivate")]
    public Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken) =>
        Transition(id, EnrollmentStatus.Active, "Reactivated", cancellationToken);

    [HttpPost("{id:guid}/complete")]
    public Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken) =>
        Transition(id, EnrollmentStatus.Completed, "Completed", cancellationToken);

    [HttpPost("{id:guid}/expire")]
    public Task<IActionResult> Expire(Guid id, CancellationToken cancellationToken) =>
        Transition(id, EnrollmentStatus.Expired, "Expired", cancellationToken);

    [HttpPost("{id:guid}/refund")]
    public Task<IActionResult> Refund(Guid id, CancellationToken cancellationToken) =>
        Transition(id, EnrollmentStatus.Refunded, "Refunded", cancellationToken);

    [HttpPost("bulk")]
    public async Task<IActionResult> Bulk([FromBody] BulkEnrollRequest request, CancellationToken cancellationToken)
    {
        if (request.StudentIds.Count == 0) return BadRequest(new ProblemDetails { Status = 400, Title = "No students supplied." });
        if (request.StudentIds.Count > 500) return BadRequest(new ProblemDetails { Status = 400, Title = "At most 500 students per bulk operation." });

        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == request.CourseId && item.Status == CourseStatus.Published, cancellationToken);
        if (course is null) return NotFound();

        var method = ParseMethod(request.Method);
        var now = DateTimeOffset.UtcNow;
        var initialStatus = method is EnrollmentMethod.Free or EnrollmentMethod.Administrator
            ? EnrollmentStatus.Active
            : EnrollmentStatus.Pending;

        var created = 0;
        var skipped = 0;
        foreach (var studentId in request.StudentIds.Distinct())
        {
            var existing = await dbContext.Enrollments
                .SingleOrDefaultAsync(item => item.StudentUserId == studentId && item.CourseId == course.Id, cancellationToken);
            if (existing is not null)
            {
                skipped++;
                continue;
            }

            var enrollment = new Enrollment
            {
                Id = Guid.NewGuid(),
                StudentUserId = studentId,
                CourseId = course.Id,
                EnrolledAtUtc = now,
                Status = initialStatus,
                Method = method,
                LastModifiedAtUtc = now,
                CourseVersion = course.Version ?? "1.0",
                TermsAccepted = true,
                TermsAcceptedAtUtc = now,
                ActivatedAtUtc = initialStatus == EnrollmentStatus.Active ? now : null
            };
            dbContext.Enrollments.Add(enrollment);
            await dbContext.SaveChangesAsync(cancellationToken);
            await enrollmentService.RecordHistoryAsync(enrollment, null, initialStatus, GetActorId(), "Bulk enrolled", cancellationToken);
            created++;
        }

        return Ok(new { Created = created, Skipped = skipped });
    }

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] ImportEnrollmentsRequest request, CancellationToken cancellationToken)
    {
        if (request.Items.Count == 0) return BadRequest(new ProblemDetails { Status = 400, Title = "No rows supplied." });
        if (request.Items.Count > 1000) return BadRequest(new ProblemDetails { Status = 400, Title = "At most 1000 rows per import." });

        var now = DateTimeOffset.UtcNow;
        var created = 0;
        var errors = new List<string>();

        foreach (var item in request.Items)
        {
            var user = await dbContext.Users.AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Email == item.Email, cancellationToken);
            if (user is null)
            {
                errors.Add($"Unknown user: {item.Email}");
                continue;
            }

            var course = await dbContext.Courses.AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Id == item.CourseId && candidate.Status == CourseStatus.Published, cancellationToken);
            if (course is null)
            {
                errors.Add($"Unknown/unpublished course {item.CourseId} for {item.Email}");
                continue;
            }

            var existing = await dbContext.Enrollments
                .SingleOrDefaultAsync(candidate => candidate.StudentUserId == user.Id && candidate.CourseId == course.Id, cancellationToken);
            if (existing is not null)
            {
                errors.Add($"Already enrolled: {item.Email} / {course.Title}");
                continue;
            }

            var method = ParseMethod(item.Method);
            var initialStatus = method is EnrollmentMethod.Free or EnrollmentMethod.Administrator
                ? EnrollmentStatus.Active
                : EnrollmentStatus.Pending;
            var enrollment = new Enrollment
            {
                Id = Guid.NewGuid(),
                StudentUserId = user.Id,
                CourseId = course.Id,
                EnrolledAtUtc = now,
                Status = initialStatus,
                Method = method,
                LastModifiedAtUtc = now,
                CourseVersion = course.Version ?? "1.0",
                TermsAccepted = true,
                TermsAcceptedAtUtc = now,
                ActivatedAtUtc = initialStatus == EnrollmentStatus.Active ? now : null
            };
            dbContext.Enrollments.Add(enrollment);
            await dbContext.SaveChangesAsync(cancellationToken);
            await enrollmentService.RecordHistoryAsync(enrollment, null, initialStatus, GetActorId(), "Imported", cancellationToken);
            created++;
        }

        return Ok(new { Created = created, Errors = errors });
    }

    private IQueryable<AdminEnrollmentResponse> BuildQuery(
        string? search,
        string? status,
        string? method,
        Guid? courseId,
        Guid? studentId,
        DateTimeOffset? from,
        DateTimeOffset? to)
    {
        var query = dbContext.Enrollments.AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .Include(enrollment => enrollment.Sponsor)
            .AsQueryable();

        if (courseId.HasValue) query = query.Where(enrollment => enrollment.CourseId == courseId.Value);
        if (studentId.HasValue) query = query.Where(enrollment => enrollment.StudentUserId == studentId.Value);
        if (from.HasValue) query = query.Where(enrollment => enrollment.EnrolledAtUtc >= from.Value);
        if (to.HasValue) query = query.Where(enrollment => enrollment.EnrolledAtUtc <= to.Value);

        if (Enum.TryParse<EnrollmentStatus>(status, ignoreCase: true, out var parsedStatus))
            query = query.Where(enrollment => enrollment.Status == parsedStatus);
        if (Enum.TryParse<EnrollmentMethod>(method, ignoreCase: true, out var parsedMethod))
            query = query.Where(enrollment => enrollment.Method == parsedMethod);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(enrollment =>
                enrollment.Student.FirstName.Contains(term)
                || enrollment.Student.LastName.Contains(term)
                || enrollment.Student.Email.Contains(term)
                || enrollment.Course.Title.Contains(term));
        }

        return query.Select(enrollment => new AdminEnrollmentResponse(
            enrollment.Id,
            enrollment.StudentUserId,
            enrollment.Student.FirstName + " " + enrollment.Student.LastName,
            enrollment.Student.Email,
            enrollment.CourseId,
            enrollment.Course.Title,
            enrollment.Status.ToString(),
            enrollment.Method.ToString(),
            enrollment.EnrolledAtUtc,
            enrollment.ExpiresAtUtc,
            enrollment.AmountPaid,
            enrollment.Currency,
            enrollment.Sponsor != null ? enrollment.Sponsor.FirstName + " " + enrollment.Sponsor.LastName : null,
            enrollment.ScholarshipReference,
            enrollment.SubscriptionId,
            enrollment.CourseVersion,
            enrollment.TermsAccepted,
            enrollment.TermsAcceptedAtUtc,
            enrollment.TransactionReference));
    }

    private async Task<IActionResult> Transition(Guid id, EnrollmentStatus target, string note, CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.Enrollments.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (enrollment is null) return NotFound();

        try
        {
            await enrollmentService.TransitionAsync(enrollment, target, GetActorId(), note, cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = exception.Message });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { enrollment.Id, Status = enrollment.Status.ToString() });
    }

    private Guid? GetActorId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;

    private static EnrollmentMethod ParseMethod(string? value) =>
        Enum.TryParse<EnrollmentMethod>(value, ignoreCase: true, out var method) ? method : EnrollmentMethod.Free;

    private static string Escape(string? value)
    {
        value ??= string.Empty;
        return value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}