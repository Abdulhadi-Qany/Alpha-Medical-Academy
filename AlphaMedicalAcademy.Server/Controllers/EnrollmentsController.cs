using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/enrollments")]
[Authorize]
public sealed class EnrollmentsController(
    ApplicationDbContext dbContext,
    IEnrollmentService enrollmentService,
    INotificationService notifications) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId)
            .Include(enrollment => enrollment.Course)
                .ThenInclude(course => course.Department)
            .Include(enrollment => enrollment.Course)
                .ThenInclude(course => course.Category)
            .Include(enrollment => enrollment.Course)
                .ThenInclude(course => course.Instructor)
            .OrderByDescending(enrollment => enrollment.EnrolledAtUtc)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        return Ok(enrollments.Select(enrollment => ToStudentResponse(enrollment, now)));
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var enrollmentIds = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId)
            .Select(enrollment => enrollment.Id)
            .ToListAsync(cancellationToken);
        if (enrollmentIds.Count == 0) return Ok(Array.Empty<EnrollmentHistoryEntryResponse>());

        var history = await dbContext.EnrollmentStatusHistories.AsNoTracking()
            .Where(entry => enrollmentIds.Contains(entry.EnrollmentId))
            .OrderByDescending(entry => entry.ChangedAtUtc)
            .Select(entry => new EnrollmentHistoryEntryResponse(
                entry.Id,
                entry.FromStatus == null ? null : entry.FromStatus.ToString(),
                entry.ToStatus.ToString(),
                entry.ChangedByUserId,
                entry.ChangedAtUtc,
                entry.Note))
            .ToListAsync(cancellationToken);

        return Ok(history);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetStatus(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var enrollment = await dbContext.Enrollments.AsNoTracking()
            .Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == id && item.StudentUserId == studentId, cancellationToken);
        if (enrollment is null) return NotFound();

        var history = await dbContext.EnrollmentStatusHistories.AsNoTracking()
            .Where(entry => entry.EnrollmentId == id)
            .OrderByDescending(entry => entry.ChangedAtUtc)
            .Select(entry => new EnrollmentHistoryEntryResponse(
                entry.Id,
                entry.FromStatus == null ? null : entry.FromStatus.ToString(),
                entry.ToStatus.ToString(),
                entry.ChangedByUserId,
                entry.ChangedAtUtc,
                entry.Note))
            .ToListAsync(cancellationToken);

        return Ok(new { Enrollment = ToStudentResponse(enrollment, DateTimeOffset.UtcNow), History = history });
    }

    [HttpPost("courses/{courseId:guid}")]
    public async Task<IActionResult> EnrollInCourse(Guid courseId, [FromBody] EnrollRequest? request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        request ??= new EnrollRequest(null, false, null, null, null, null, null);

        var course = await dbContext.Courses.AsNoTracking()
            .Include(item => item.Department)
            .Include(item => item.Category)
            .Include(item => item.Instructor)
            .SingleOrDefaultAsync(item => item.Id == courseId && item.Status == CourseStatus.Published, cancellationToken);
        if (course is null) return NotFound();

        var method = ParseMethod(request.Method);
        var effectivePrice = course.DiscountPrice ?? course.Price;

        var validation = ValidateMethod(method, effectivePrice, request);
        if (validation is not null) return validation;

        var existing = await dbContext.Enrollments
            .SingleOrDefaultAsync(item => item.StudentUserId == studentId && item.CourseId == courseId, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var initialStatus = InitialStatus(method);

        if (existing is not null)
        {
            if (existing.Status is EnrollmentStatus.Active or EnrollmentStatus.Completed)
            {
                return Ok(ToStudentResponse(existing, now));
            }

            await enrollmentService.TransitionAsync(existing, initialStatus, studentId, "Re-enrolled", cancellationToken);
            ApplyMethodDetails(existing, method, effectivePrice, request, now);
            existing.LastModifiedAtUtc = now;
            await dbContext.SaveChangesAsync(cancellationToken);
            await NotifyEnrollmentAsync(studentId, course, existing.Id, cancellationToken);
            return Ok(ToStudentResponse(existing, now));
        }

        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            CourseId = courseId,
            EnrolledAtUtc = now,
            Status = initialStatus,
            Method = method,
            LastModifiedAtUtc = now
        };
        ApplyMethodDetails(enrollment, method, effectivePrice, request, now);
        if (initialStatus == EnrollmentStatus.Active) enrollment.ActivatedAtUtc = now;

        dbContext.Enrollments.Add(enrollment);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Duplicate active enrollment (unique index) — return the existing record.
            var raced = await dbContext.Enrollments.AsNoTracking()
                .SingleOrDefaultAsync(item => item.StudentUserId == studentId && item.CourseId == courseId, cancellationToken);
            if (raced is not null) return Ok(ToStudentResponse(raced, now));
            throw;
        }

        await enrollmentService.RecordHistoryAsync(enrollment, null, initialStatus, studentId, "Enrolled", cancellationToken);
        await NotifyEnrollmentAsync(studentId, course, enrollment.Id, cancellationToken);
        return CreatedAtAction(nameof(GetStatus), new { id = enrollment.Id }, ToStudentResponse(enrollment, now));
    }

    private async Task NotifyEnrollmentAsync(Guid studentId, Course course, Guid enrollmentId, CancellationToken cancellationToken)
    {
        var status = course.Status == CourseStatus.Published ? "You're enrolled" : "Enrollment received";
        await notifications.NotifyAsync(studentId, NotificationCategory.Enrollment,
            $"{status}: {course.Title}",
            $"Your enrollment in {course.Title} is confirmed. Start learning now.",
            link: $"/courses/{course.Id}", type: "Enrollment", dedupeKey: $"enroll:{enrollmentId}",
            emailTemplateKey: "enrollment", cancellationToken: cancellationToken);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        return await ApplyOwnerTransition(id, studentId, EnrollmentStatus.Cancelled, "Cancelled by student", cancellationToken);
    }

    [HttpPost("{id:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        return await ApplyOwnerTransition(id, studentId, EnrollmentStatus.Active, "Reactivated by student", cancellationToken);
    }

    private async Task<IActionResult> ApplyOwnerTransition(Guid id, Guid studentId, EnrollmentStatus target, string note, CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.Enrollments
            .Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == id && item.StudentUserId == studentId, cancellationToken);
        if (enrollment is null) return NotFound();

        try
        {
            await enrollmentService.TransitionAsync(enrollment, target, studentId, note, cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = exception.Message });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToStudentResponse(enrollment, DateTimeOffset.UtcNow));
    }

    private IActionResult? ValidateMethod(EnrollmentMethod method, decimal price, EnrollRequest request)
    {
        switch (method)
        {
            case EnrollmentMethod.Paid when !request.PaymentConfirmed:
                return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Paid enrollment requires payment confirmation." });
            case EnrollmentMethod.Paid when price <= 0:
                return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This course is free; use free enrollment instead." });
            case EnrollmentMethod.Subscription when string.IsNullOrWhiteSpace(request.SubscriptionId):
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A subscription id is required for subscription enrollment." });
            case EnrollmentMethod.InvitationOnly when string.IsNullOrWhiteSpace(request.InvitationToken):
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "An invitation token is required for invitation-only enrollment." });
            case EnrollmentMethod.InstitutionSponsored when request.SponsorUserId is null:
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A sponsor is required for institution-sponsored enrollment." });
            default:
                return null;
        }
    }

    private static EnrollmentMethod ParseMethod(string? value) =>
        Enum.TryParse<EnrollmentMethod>(value, ignoreCase: true, out var method) ? method : EnrollmentMethod.Free;

    private static EnrollmentStatus InitialStatus(EnrollmentMethod method) =>
        method is EnrollmentMethod.Free or EnrollmentMethod.Subscription or EnrollmentMethod.Administrator
            ? EnrollmentStatus.Active
            : EnrollmentStatus.Pending;

    private static void ApplyMethodDetails(Enrollment enrollment, EnrollmentMethod method, decimal price, EnrollRequest request, DateTimeOffset now)
    {
        enrollment.Method = method;
        enrollment.AmountPaid = method == EnrollmentMethod.Paid ? price : 0;
        enrollment.SubscriptionId = method == EnrollmentMethod.Subscription ? request.SubscriptionId : null;
        enrollment.InvitationToken = method == EnrollmentMethod.InvitationOnly ? request.InvitationToken : null;
        enrollment.SponsorUserId = method == EnrollmentMethod.InstitutionSponsored ? request.SponsorUserId : null;
        enrollment.ScholarshipReference = method == EnrollmentMethod.Scholarship ? request.ScholarshipReference : null;
        enrollment.ExpiresAtUtc = request.ExpiresAtUtc;
        enrollment.LastModifiedAtUtc = now;
    }

    private static StudentEnrollmentResponse ToStudentResponse(Enrollment enrollment, DateTimeOffset now)
    {
        var canAccess = (enrollment.Status is EnrollmentStatus.Active or EnrollmentStatus.Completed)
            && (enrollment.ExpiresAtUtc is null || enrollment.ExpiresAtUtc > now);
        return new StudentEnrollmentResponse(
            enrollment.Id,
            enrollment.CourseId,
            enrollment.Course.Title,
            enrollment.Course.Slug,
            enrollment.Course.ThumbnailUrl,
            enrollment.Status.ToString(),
            enrollment.Method.ToString(),
            enrollment.EnrolledAtUtc,
            enrollment.ActivatedAtUtc,
            enrollment.ExpiresAtUtc,
            enrollment.CompletedAtUtc,
            enrollment.CancelledAtUtc,
            enrollment.AmountPaid,
            enrollment.Currency,
            canAccess);
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}