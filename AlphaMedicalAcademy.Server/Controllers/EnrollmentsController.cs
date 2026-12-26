using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/enrollments")]
[Authorize]
public sealed class EnrollmentsController(
    ApplicationDbContext dbContext,
    IEnrollmentService enrollmentService,
    INotificationService notifications,
    IHubContext<DashboardHub> dashboardHub) : ControllerBase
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
        return Ok(enrollments.Select(enrollment => ToStudentResponse(enrollment, now, enrollment.Course.CourseStartUtc, enrollment.Course.CourseEndUtc)));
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

        var now = DateTimeOffset.UtcNow;
        return Ok(new { Enrollment = ToStudentResponse(enrollment, now, enrollment.Course.CourseStartUtc, enrollment.Course.CourseEndUtc), History = history });
    }

    [HttpPost("courses/{courseId:guid}")]
    public async Task<IActionResult> EnrollInCourse(Guid courseId, [FromBody] EnrollRequest? request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        request ??= new EnrollRequest(null, false, null, null, null, null, null, false, null);

        var course = await dbContext.Courses.AsNoTracking()
            .Include(item => item.Department)
            .Include(item => item.Category)
            .Include(item => item.Instructor)
            .Include(item => item.Prerequisites)
            .SingleOrDefaultAsync(item => item.Id == courseId && item.Status == CourseStatus.Published, cancellationToken);
        if (course is null) return NotFound();

        var now = DateTimeOffset.UtcNow;

        // Enrollment window validation
        if (course.EnrollmentStartUtc.HasValue && now < course.EnrollmentStartUtc.Value)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Enrollment has not started yet.", Detail = $"Enrollment opens on {course.EnrollmentStartUtc.Value:yyyy-MM-dd HH:mm} UTC." });
        if (course.EnrollmentEndUtc.HasValue && now > course.EnrollmentEndUtc.Value)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Enrollment has ended.", Detail = $"Enrollment closed on {course.EnrollmentEndUtc.Value:yyyy-MM-dd HH:mm} UTC." });

        // Prerequisite validation (only for mandatory prerequisites)
        var prereqValidation = await ValidatePrerequisitesAsync(course, studentId, cancellationToken);
        if (prereqValidation is not null) return prereqValidation;

        var method = ParseMethod(request.Method);
        var effectivePrice = course.DiscountPrice ?? course.Price;

        var validation = ValidateMethod(method, effectivePrice, request);
        if (validation is not null) return validation;

        // Terms acceptance required for enrollment
        if (!request.TermsAccepted)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Terms not accepted",
                Detail = "You must accept the enrollment terms to proceed."
            });
        }

        var existing = await dbContext.Enrollments
            .SingleOrDefaultAsync(item => item.StudentUserId == studentId && item.CourseId == courseId, cancellationToken);

        var initialStatus = InitialStatus(method);

        if (existing is not null)
        {
            if (existing.Status is EnrollmentStatus.Active or EnrollmentStatus.Completed)
            {
                return Ok(ToStudentResponse(existing, now, course.CourseStartUtc, course.CourseEndUtc));
            }

            await enrollmentService.TransitionAsync(existing, initialStatus, studentId, "Re-enrolled", cancellationToken);
            ApplyMethodDetails(existing, method, effectivePrice, request, now);
            existing.LastModifiedAtUtc = now;
            await dbContext.SaveChangesAsync(cancellationToken);
            await NotifyEnrollmentAsync(studentId, course, existing.Id, cancellationToken);
            return Ok(ToStudentResponse(existing, now, course.CourseStartUtc, course.CourseEndUtc));
        }

        // Capacity check
        if (course.MaxCapacity.HasValue && course.MaxCapacity.Value > 0)
        {
            var activeCount = await dbContext.Enrollments.CountAsync(
                e => e.CourseId == courseId && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed), cancellationToken);

            if (activeCount >= course.MaxCapacity.Value)
            {
                // Check if already on waitlist
                var existingWaitlist = await dbContext.CourseWaitlists
                    .SingleOrDefaultAsync(w => w.CourseId == courseId && w.StudentUserId == studentId, cancellationToken);
                if (existingWaitlist is not null)
                {
                    return Conflict(new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "Already on waitlist",
                        Detail = $"You are already on the waitlist at position {existingWaitlist.Position}."
                    });
                }

                // Add to waitlist
                var nextPosition = await dbContext.CourseWaitlists
                    .Where(w => w.CourseId == courseId && w.Status == WaitlistStatus.Waiting)
                    .MaxAsync(w => (int?)w.Position, cancellationToken) ?? 0;
                nextPosition++;

                var waitlistEntry = new CourseWaitlist
                {
                    Id = Guid.NewGuid(),
                    CourseId = courseId,
                    StudentUserId = studentId,
                    Position = nextPosition,
                    JoinedAtUtc = now,
                    Status = WaitlistStatus.Waiting
                };
                dbContext.CourseWaitlists.Add(waitlistEntry);
                await dbContext.SaveChangesAsync(cancellationToken);

                return Conflict(new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Course is full",
                    Detail = $"Course has reached maximum capacity. You have been added to the waitlist at position {nextPosition}.",
                    Extensions = { ["waitlistPosition"] = nextPosition, ["waitlistId"] = waitlistEntry.Id }
                });
            }
        }

        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            CourseId = courseId,
            EnrolledAtUtc = now,
            Status = initialStatus,
            Method = method,
            LastModifiedAtUtc = now,
            CourseVersion = course.Version ?? "1.0",
            TermsAccepted = true,
            TermsAcceptedAtUtc = now,
            TransactionReference = request.TransactionReference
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
                .Include(e => e.Course)
                .SingleOrDefaultAsync(item => item.StudentUserId == studentId && item.CourseId == courseId, cancellationToken);
            if (raced is not null) return Ok(ToStudentResponse(raced, now, raced.Course.CourseStartUtc, raced.Course.CourseEndUtc));
            throw;
        }

        await enrollmentService.RecordHistoryAsync(enrollment, null, initialStatus, studentId, "Enrolled", cancellationToken);
        await NotifyEnrollmentAsync(studentId, course, enrollment.Id, cancellationToken);

        // Trigger real-time dashboard update
        await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
            "dashboardUpdated",
            new { type = "enrollmentChanged", enrollmentId = enrollment.Id, courseId = course.Id, status = initialStatus.ToString(), enrolledAtUtc = enrollment.EnrolledAtUtc },
            cancellationToken);

        return CreatedAtAction(nameof(GetStatus), new { id = enrollment.Id }, ToStudentResponse(enrollment, now, course.CourseStartUtc, course.CourseEndUtc));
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
        var now = DateTimeOffset.UtcNow;

        // Trigger real-time dashboard update
        await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
            "dashboardUpdated",
            new { type = "enrollmentChanged", enrollmentId = enrollment.Id, courseId = enrollment.CourseId, status = target.ToString(), changedAtUtc = DateTimeOffset.UtcNow },
            cancellationToken);

        return Ok(ToStudentResponse(enrollment, now, enrollment.Course.CourseStartUtc, enrollment.Course.CourseEndUtc));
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
        enrollment.TransactionReference = request.TransactionReference;
        enrollment.LastModifiedAtUtc = now;
    }

    private static StudentEnrollmentResponse ToStudentResponse(Enrollment enrollment, DateTimeOffset now, DateTimeOffset? courseStartUtc = null, DateTimeOffset? courseEndUtc = null)
    {
        var canAccess = (enrollment.Status is EnrollmentStatus.Active or EnrollmentStatus.Completed)
            && (enrollment.ExpiresAtUtc is null || enrollment.ExpiresAtUtc > now)
            && (courseStartUtc is null || courseStartUtc <= now)
            && (courseEndUtc is null || courseEndUtc >= now);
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
            canAccess,
            enrollment.CourseVersion,
            enrollment.TermsAccepted,
            enrollment.TermsAcceptedAtUtc,
            enrollment.TransactionReference);
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    private async Task<IActionResult?> ValidatePrerequisitesAsync(Course course, Guid studentId, CancellationToken cancellationToken)
    {
        var mandatoryPrereqs = course.Prerequisites.Where(p => p.IsMandatory).ToList();
        if (mandatoryPrereqs.Count == 0) return null;

        var missing = new List<string>();

        foreach (var prereq in mandatoryPrereqs)
        {
            switch (prereq.Type)
            {
                case PrerequisiteType.Course:
                    if (prereq.RequiredCourseId.HasValue)
                    {
                        var hasCompleted = await dbContext.Enrollments.AsNoTracking().AnyAsync(
                            e => e.StudentUserId == studentId
                                && e.CourseId == prereq.RequiredCourseId.Value
                                && e.Status == EnrollmentStatus.Completed, cancellationToken);
                        if (!hasCompleted)
                        {
                            var reqCourse = await dbContext.Courses.AsNoTracking()
                                .Where(c => c.Id == prereq.RequiredCourseId.Value)
                                .Select(c => c.Title)
                                .FirstOrDefaultAsync(cancellationToken);
                            missing.Add($"Course: {reqCourse ?? "Unknown"}");
                        }
                    }
                    break;
                case PrerequisiteType.Certification:
                    if (!string.IsNullOrWhiteSpace(prereq.RequiredCertification))
                    {
                        var hasCert = await dbContext.CourseCertificates.AsNoTracking().AnyAsync(
                            c => c.Enrollment.StudentUserId == studentId
                                && c.Template!.Name.Contains(prereq.RequiredCertification)
                                && c.Status == CertificateStatus.Issued, cancellationToken);
                        if (!hasCert)
                        {
                            missing.Add($"Certification: {prereq.RequiredCertification}");
                        }
                    }
                    break;
                case PrerequisiteType.Knowledge:
                    if (!string.IsNullOrWhiteSpace(prereq.RequiredKnowledge))
                    {
                        // Knowledge prerequisites are informational - cannot be automatically verified
                        // They are validated manually by admins or through assessments
                        missing.Add($"Knowledge: {prereq.RequiredKnowledge} (manual verification required)");
                    }
                    break;
            }
        }

        if (missing.Count > 0)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Prerequisites not met",
                Detail = "You must complete the following prerequisites before enrolling: " + string.Join("; ", missing),
                Extensions = { ["missingPrerequisites"] = missing }
            });
        }

        return null;
    }

    [HttpPost("courses/{courseId:guid}/waitlist")]
    public async Task<IActionResult> JoinWaitlist(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == courseId && c.Status == CourseStatus.Published, cancellationToken);
        if (course is null) return NotFound();

        if (!course.MaxCapacity.HasValue || course.MaxCapacity.Value <= 0)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "This course does not have a waitlist (no capacity limit)." });

        var now = DateTimeOffset.UtcNow;

        // Check enrollment window
        if (course.EnrollmentStartUtc.HasValue && now < course.EnrollmentStartUtc.Value)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Enrollment has not started yet." });
        if (course.EnrollmentEndUtc.HasValue && now > course.EnrollmentEndUtc.Value)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Enrollment has ended." });

        // Check if already enrolled
        var existingEnrollment = await dbContext.Enrollments
            .SingleOrDefaultAsync(e => e.StudentUserId == studentId && e.CourseId == courseId, cancellationToken);
        if (existingEnrollment is not null && existingEnrollment.Status is EnrollmentStatus.Active or EnrollmentStatus.Completed)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Already enrolled in this course." });

        // Check if already on waitlist
        var existingWaitlist = await dbContext.CourseWaitlists
            .SingleOrDefaultAsync(w => w.CourseId == courseId && w.StudentUserId == studentId, cancellationToken);
        if (existingWaitlist is not null)
        {
            if (existingWaitlist.Status == WaitlistStatus.Waiting)
                return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Already on waitlist", Detail = $"Position: {existingWaitlist.Position}" });
            if (existingWaitlist.Status == WaitlistStatus.Notified)
                return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Already notified", Detail = "You have been notified of an available spot. Please enroll." });
        }

        // Add to waitlist
        var nextPosition = await dbContext.CourseWaitlists
            .Where(w => w.CourseId == courseId && w.Status == WaitlistStatus.Waiting)
            .MaxAsync(w => (int?)w.Position, cancellationToken) ?? 0;
        nextPosition++;

        var waitlistEntry = new CourseWaitlist
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            StudentUserId = studentId,
            Position = nextPosition,
            JoinedAtUtc = now,
            Status = WaitlistStatus.Waiting
        };
        dbContext.CourseWaitlists.Add(waitlistEntry);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { waitlistId = waitlistEntry.Id, position = nextPosition, joinedAtUtc = now });
    }

    [HttpDelete("courses/{courseId:guid}/waitlist")]
    public async Task<IActionResult> LeaveWaitlist(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var waitlistEntry = await dbContext.CourseWaitlists
            .SingleOrDefaultAsync(w => w.CourseId == courseId && w.StudentUserId == studentId, cancellationToken);
        if (waitlistEntry is null) return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Not on waitlist for this course." });

        waitlistEntry.Status = WaitlistStatus.Cancelled;
        await dbContext.SaveChangesAsync(cancellationToken);

        // Recalculate positions for remaining waitlist entries
        await RecalculateWaitlistPositionsAsync(courseId, cancellationToken);

        return NoContent();
    }

    [HttpGet("courses/{courseId:guid}/waitlist/me")]
    public async Task<IActionResult> GetMyWaitlistStatus(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var waitlistEntry = await dbContext.CourseWaitlists.AsNoTracking()
            .Include(w => w.Course)
            .SingleOrDefaultAsync(w => w.CourseId == courseId && w.StudentUserId == studentId, cancellationToken);
        if (waitlistEntry is null) return Ok(null);

        return Ok(new
        {
            waitlistId = waitlistEntry.Id,
            courseId = waitlistEntry.CourseId,
            courseTitle = waitlistEntry.Course.Title,
            position = waitlistEntry.Position,
            status = waitlistEntry.Status.ToString(),
            joinedAtUtc = waitlistEntry.JoinedAtUtc,
            notifiedAtUtc = waitlistEntry.NotifiedAtUtc,
            expiresAtUtc = waitlistEntry.ExpiresAtUtc
        });
    }

    private async Task RecalculateWaitlistPositionsAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var entries = await dbContext.CourseWaitlists
            .Where(w => w.CourseId == courseId && w.Status == WaitlistStatus.Waiting)
            .OrderBy(w => w.JoinedAtUtc)
            .ToListAsync(cancellationToken);

        for (int i = 0; i < entries.Count; i++)
        {
            entries[i].Position = i + 1;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}