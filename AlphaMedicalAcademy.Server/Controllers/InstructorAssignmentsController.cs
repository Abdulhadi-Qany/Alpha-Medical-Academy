using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/assignments")]
[Authorize(Policy = PermissionCatalog.CoursesManage)]
public sealed class InstructorAssignmentsController(
    ApplicationDbContext dbContext,
    INotificationService notifications) : ControllerBase
{
    [HttpGet("/api/v1/instructor/assignments/dashboard")]
    public async Task<IActionResult> GetInstructorDashboard(CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(rawUserId, out var userId)) return Unauthorized();

        var courseIds = await dbContext.Courses.AsNoTracking()
            .Where(course => course.InstructorUserId == userId ||
                course.Instructors.Any(instructor => instructor.InstructorUserId == userId))
            .Select(course => course.Id).ToListAsync(cancellationToken);
        var assignments = await dbContext.CourseAssignments.AsNoTracking()
            .Include(assignment => assignment.Course)
            .Include(assignment => assignment.Submissions)
            .Where(assignment => courseIds.Contains(assignment.CourseId))
            .ToListAsync(cancellationToken);
        var submissions = assignments.SelectMany(assignment => assignment.Submissions).ToList();
        var now = DateTimeOffset.UtcNow;
        var graded = submissions.Count(submission => submission.Status == AssignmentSubmissionStatus.Graded);
        var pending = submissions.Count(submission =>
            submission.Status is AssignmentSubmissionStatus.Submitted
                or AssignmentSubmissionStatus.Late
                or AssignmentSubmissionStatus.UnderReview);
        var late = submissions.Count(submission => submission.IsLate);
        var scores = submissions.Where(submission => submission.Score.HasValue)
            .Select(submission => (double)submission.Score!.Value).ToList();

        var recent = assignments.OrderByDescending(assignment => assignment.UpdatedAtUtc)
            .Take(12).Select(assignment => new InstructorAssignmentSummary(
                assignment.Id, assignment.Title, assignment.CourseId, assignment.Course.Title,
                assignment.Status.ToString(), assignment.MaxScore, assignment.DueAtUtc,
                assignment.Submissions.Count, assignment.Submissions.Count(submission =>
                    submission.Status is AssignmentSubmissionStatus.Submitted
                        or AssignmentSubmissionStatus.Late
                        or AssignmentSubmissionStatus.UnderReview),
                assignment.Submissions.Count(submission => submission.Status == AssignmentSubmissionStatus.Graded),
                assignment.Submissions.Count(submission => submission.IsLate),
                assignment.Submissions.Where(submission => submission.Score.HasValue)
                    .Select(submission => (double)submission.Score!.Value).DefaultIfEmpty(0).Average(),
                assignment.UpdatedAtUtc)).ToList();

        return Ok(new InstructorAssignmentDashboard(
            assignments.Count,
            assignments.Count(assignment => assignment.Status == AssignmentPublicationStatus.Published),
            assignments.Count(assignment => assignment.Status == AssignmentPublicationStatus.Draft),
            assignments.Count(assignment => assignment.Status == AssignmentPublicationStatus.Published &&
                (!assignment.DueAtUtc.HasValue || assignment.DueAtUtc.Value >= now)),
            submissions.Count, pending, graded, late,
            scores.Count == 0 ? 0 : Math.Round(scores.Average(), 1), recent));
    }

    [HttpGet("/api/v1/instructor/assignments")]
    public async Task<IActionResult> ListInstructorAssignments(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] Guid? courseId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(rawUserId, out var userId)) return Unauthorized();
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var courseIds = await dbContext.Courses.AsNoTracking()
            .Where(course => course.InstructorUserId == userId ||
                course.Instructors.Any(instructor => instructor.InstructorUserId == userId))
            .Select(course => course.Id).ToListAsync(cancellationToken);
        if (courseId.HasValue) courseIds = courseIds.Where(id => id == courseId.Value).ToList();

        var query = dbContext.CourseAssignments.AsNoTracking()
            .Include(assignment => assignment.Course)
            .Include(assignment => assignment.Submissions)
            .Where(assignment => courseIds.Contains(assignment.CourseId));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(assignment => assignment.Title.Contains(term) ||
                assignment.Description.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<AssignmentPublicationStatus>(status, true, out var statusValue))
            query = query.Where(assignment => assignment.Status == statusValue);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(assignment => assignment.UpdatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(assignment => new InstructorAssignmentSummary(
                assignment.Id, assignment.Title, assignment.CourseId, assignment.Course.Title,
                assignment.Status.ToString(), assignment.MaxScore, assignment.DueAtUtc,
                assignment.Submissions.Count,
                assignment.Submissions.Count(submission =>
                    submission.Status == AssignmentSubmissionStatus.Submitted ||
                    submission.Status == AssignmentSubmissionStatus.Late ||
                    submission.Status == AssignmentSubmissionStatus.UnderReview),
                assignment.Submissions.Count(submission => submission.Status == AssignmentSubmissionStatus.Graded),
                assignment.Submissions.Count(submission => submission.IsLate),
                assignment.Submissions.Where(submission => submission.Score.HasValue)
                    .Select(submission => (double)submission.Score!.Value).Any()
                    ? assignment.Submissions.Where(submission => submission.Score.HasValue)
                        .Average(submission => (double)submission.Score!.Value)
                    : 0,
                assignment.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorAssignmentPage(items, page, pageSize, total));
    }

    [HttpGet]
    public async Task<IActionResult> GetAssignments(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var assignments = await dbContext.CourseAssignments.AsNoTracking()
            .Where(assignment => assignment.CourseId == courseId)
            .OrderBy(assignment => assignment.CreatedAtUtc)
            .Select(assignment => new AssignmentResponse(assignment.Id, assignment.Title, assignment.Description,
                assignment.Instructions, assignment.SectionId, assignment.LessonId, assignment.MaxScore,
                assignment.PassingMarks, assignment.StartsAtUtc, assignment.DueAtUtc,
                assignment.LateSubmissionPolicy, assignment.ResubmissionPolicy, assignment.AllowLateSubmissions,
                assignment.AllowResubmissions, assignment.AllowedFileTypes, assignment.MaxUploadSizeMb,
                assignment.ReferenceAttachments, assignment.RubricJson, assignment.AllowExternalLink,
                assignment.GroupMode, assignment.GroupMaxSize, assignment.AllowStudentGroupFormation,
                assignment.GroupFormationDeadlineUtc,
                assignment.Submissions.Count))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new AssignmentListResponse(CanEditAssignments(course), assignments));
    }

    [HttpGet("{assignmentId:guid}")]
    public async Task<IActionResult> GetAssignment(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.AsNoTracking()
            .Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();

        var submissionCount = await dbContext.AssignmentSubmissions.CountAsync(s => s.AssignmentId == assignmentId, cancellationToken);
        var groupCount = await dbContext.AssignmentGroups.CountAsync(g => g.AssignmentId == assignmentId, cancellationToken);
        return Ok(ToResponse(assignment, submissionCount, groupCount));
    }

    [HttpPost]
    public async Task<IActionResult> CreateAssignment(Guid courseId, AssignmentRequest request, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();
        if (!CanEditAssignments(course)) return ContentLocked();

        var assignment = new CourseAssignment
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            SectionId = request.SectionId,
            LessonId = request.LessonId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Instructions = request.Instructions.Trim(),
            MaxScore = request.MaxScore,
            PassingMarks = request.PassingMarks,
            StartsAtUtc = request.StartsAtUtc?.ToUniversalTime(),
            DueAtUtc = request.DueAtUtc?.ToUniversalTime(),
            LateSubmissionPolicy = NormalizeOptional(request.LateSubmissionPolicy),
            ResubmissionPolicy = NormalizeOptional(request.ResubmissionPolicy),
            AllowLateSubmissions = request.AllowLateSubmissions,
            AllowResubmissions = request.AllowResubmissions,
            AllowedFileTypes = NormalizeFileTypes(request.AllowedFileTypes),
            MaxUploadSizeMb = request.MaxUploadSizeMb is > 0 and <= 100 ? request.MaxUploadSizeMb : 20,
            ReferenceAttachments = SerializeReferences(request.ReferenceAttachments),
            RubricJson = SerializeRubric(request.Rubric),
            AllowExternalLink = request.AllowExternalLink,
            GroupMode = request.GroupMode,
            GroupMaxSize = request.GroupMaxSize,
            AllowStudentGroupFormation = request.AllowStudentGroupFormation,
            GroupFormationDeadlineUtc = request.GroupFormationDeadlineUtc?.ToUniversalTime()
        };
        dbContext.CourseAssignments.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);

        var dueText = assignment.DueAtUtc is { } due ? $" due {due:u}" : string.Empty;
        var studentIds = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
            .Select(e => e.StudentUserId).Distinct().ToListAsync(cancellationToken);
        foreach (var studentId in studentIds)
        {
            await notifications.NotifyAsync(studentId, NotificationCategory.AssignmentDeadline,
                "New assignment posted",
                $"{assignment.Title} has been posted to {course.Title}{dueText}.",
                link: $"/student/courses/{courseId}", type: "AssignmentDeadline",
                dedupeKey: $"assignment:{assignment.Id}", channels: [NotificationChannel.InApp],
                cancellationToken: cancellationToken);
        }

        return CreatedAtAction(nameof(GetAssignment), new { courseId, assignmentId = assignment.Id }, ToResponse(assignment, 0));
    }

    [HttpPut("{assignmentId:guid}")]
    public async Task<IActionResult> UpdateAssignment(Guid courseId, Guid assignmentId, AssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();
        if (!CanEditAssignments(assignment.Course)) return ContentLocked();
        if (await dbContext.AssignmentSubmissions.AnyAsync(item => item.AssignmentId == assignmentId, cancellationToken))
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "An assignment cannot be changed after a student submission exists."
            });

        assignment.SectionId = request.SectionId;
        assignment.LessonId = request.LessonId;
        assignment.Title = request.Title.Trim();
        assignment.Description = request.Description?.Trim() ?? string.Empty;
        assignment.Instructions = request.Instructions.Trim();
        assignment.MaxScore = request.MaxScore;
        assignment.PassingMarks = request.PassingMarks;
        assignment.StartsAtUtc = request.StartsAtUtc?.ToUniversalTime();
        assignment.DueAtUtc = request.DueAtUtc?.ToUniversalTime();
        assignment.LateSubmissionPolicy = NormalizeOptional(request.LateSubmissionPolicy);
        assignment.ResubmissionPolicy = NormalizeOptional(request.ResubmissionPolicy);
        assignment.AllowLateSubmissions = request.AllowLateSubmissions;
        assignment.AllowResubmissions = request.AllowResubmissions;
        assignment.AllowedFileTypes = NormalizeFileTypes(request.AllowedFileTypes);
        assignment.MaxUploadSizeMb = request.MaxUploadSizeMb is > 0 and <= 100 ? request.MaxUploadSizeMb : 20;
        assignment.ReferenceAttachments = SerializeReferences(request.ReferenceAttachments);
        assignment.RubricJson = SerializeRubric(request.Rubric);
        assignment.AllowExternalLink = request.AllowExternalLink;
        assignment.GroupMode = request.GroupMode;
        assignment.GroupMaxSize = request.GroupMaxSize;
        assignment.AllowStudentGroupFormation = request.AllowStudentGroupFormation;
        assignment.GroupFormationDeadlineUtc = request.GroupFormationDeadlineUtc?.ToUniversalTime();
        assignment.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(assignment, 0));
    }

    [HttpDelete("{assignmentId:guid}")]
    public async Task<IActionResult> DeleteAssignment(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();
        if (!CanEditAssignments(assignment.Course)) return ContentLocked();
        if (await dbContext.AssignmentSubmissions.AnyAsync(item => item.AssignmentId == assignmentId, cancellationToken))
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "An assignment with submissions cannot be deleted."
            });

        dbContext.CourseAssignments.Remove(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{assignmentId:guid}/publish")]
    public async Task<IActionResult> PublishAssignment(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();
        if (string.IsNullOrWhiteSpace(assignment.Instructions))
            return BadValidation("Assignment instructions are required.");
        if (assignment.MaxScore <= 0)
            return BadValidation("Assignment maximum score must be greater than zero.");
        assignment.Status = AssignmentPublicationStatus.Published;
        assignment.PublishedAtUtc = DateTimeOffset.UtcNow;
        assignment.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { assignment.Id, status = assignment.Status.ToString() });
    }

    [HttpPost("{assignmentId:guid}/unpublish")]
    public async Task<IActionResult> UnpublishAssignment(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();
        assignment.Status = AssignmentPublicationStatus.Unpublished;
        assignment.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { assignment.Id, status = assignment.Status.ToString() });
    }

    [HttpPost("{assignmentId:guid}/archive")]
    public async Task<IActionResult> ArchiveAssignment(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();
        assignment.Status = AssignmentPublicationStatus.Archived;
        assignment.ArchivedAtUtc = DateTimeOffset.UtcNow;
        assignment.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { assignment.Id, status = assignment.Status.ToString() });
    }

    [HttpPost("{assignmentId:guid}/duplicate")]
    public async Task<IActionResult> DuplicateAssignment(Guid courseId, Guid assignmentId,
        [FromBody] DuplicateAssignmentRequest? request, CancellationToken cancellationToken)
    {
        var source = await dbContext.CourseAssignments.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (source is null) return NotFound();
        if (!CanManageCourse(source.Course)) return Forbid();
        var copy = new CourseAssignment
        {
            Id = Guid.NewGuid(),
            CourseId = source.CourseId,
            SectionId = source.SectionId,
            LessonId = source.LessonId,
            Title = string.IsNullOrWhiteSpace(request?.Title) ? $"{source.Title} (Copy)" : request.Title.Trim(),
            Description = source.Description,
            Instructions = source.Instructions,
            MaxScore = source.MaxScore,
            PassingMarks = source.PassingMarks,
            StartsAtUtc = source.StartsAtUtc,
            DueAtUtc = source.DueAtUtc,
            LateSubmissionPolicy = source.LateSubmissionPolicy,
            ResubmissionPolicy = source.ResubmissionPolicy,
            AllowLateSubmissions = source.AllowLateSubmissions,
            AllowResubmissions = source.AllowResubmissions,
            AllowedFileTypes = source.AllowedFileTypes,
            MaxUploadSizeMb = source.MaxUploadSizeMb,
            ReferenceAttachments = source.ReferenceAttachments,
            RubricJson = source.RubricJson,
            AllowExternalLink = source.AllowExternalLink,
            GroupMode = source.GroupMode,
            GroupMaxSize = source.GroupMaxSize,
            AllowStudentGroupFormation = source.AllowStudentGroupFormation,
            GroupFormationDeadlineUtc = source.GroupFormationDeadlineUtc,
            Status = AssignmentPublicationStatus.Draft
        };
        dbContext.CourseAssignments.Add(copy);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { copy.Id });
    }

    [HttpGet("/api/v1/instructor/assignment-templates")]
    public async Task<IActionResult> GetTemplates(CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(rawUserId, out var userId)) return Unauthorized();
        var templates = await dbContext.AssignmentTemplates.AsNoTracking()
            .Where(template => template.IsSystemTemplate || template.InstructorUserId == userId)
            .OrderBy(template => template.Name)
            .Select(template => new AssignmentTemplateResponse(template.Id, template.Name,
                template.Description, template.Instructions, template.AssignmentType,
                template.MaxScore, template.PassingMarks, template.AllowLateSubmissions,
                template.AllowResubmissions, template.AllowedFileTypes, template.MaxUploadSizeMb,
                template.ReferenceAttachmentsJson, template.RubricJson,
                template.AllowExternalLink, template.GroupMode.ToString(),
                template.GroupMaxSize, template.AllowStudentGroupFormation,
                template.IsSystemTemplate))
            .ToListAsync(cancellationToken);
        return Ok(templates);
    }

    [HttpPost("/api/v1/instructor/assignment-templates")]
    public async Task<IActionResult> CreateTemplate(AssignmentTemplateRequest request, CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(rawUserId, out var userId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Instructions))
            return BadValidation("Template name and instructions are required.");
        var template = new AssignmentTemplate
        {
            Id = Guid.NewGuid(),
            InstructorUserId = userId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Instructions = request.Instructions.Trim(),
            AssignmentType = request.AssignmentType,
            MaxScore = request.MaxScore,
            PassingMarks = request.PassingMarks,
            AllowLateSubmissions = request.AllowLateSubmissions,
            AllowResubmissions = request.AllowResubmissions,
            AllowedFileTypes = NormalizeFileTypes(request.AllowedFileTypes),
            MaxUploadSizeMb = request.MaxUploadSizeMb,
            ReferenceAttachmentsJson = SerializeReferences(request.ReferenceAttachments),
            RubricJson = SerializeRubric(request.Rubric),
            AllowExternalLink = request.AllowExternalLink,
            GroupMode = request.GroupMode,
            GroupMaxSize = request.GroupMaxSize,
            AllowStudentGroupFormation = request.AllowStudentGroupFormation
        };
        dbContext.AssignmentTemplates.Add(template);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { template.Id });
    }

    [HttpPost("{assignmentId:guid}/analytics")]
    public async Task<IActionResult> GetAssignmentAnalytics(Guid courseId, Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.AsNoTracking()
            .Include(item => item.Course)
            .Include(item => item.Submissions)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();
        var submissions = assignment.Submissions
            .Where(submission => submission.Status != AssignmentSubmissionStatus.Draft).ToList();
        var graded = submissions.Where(submission => submission.Score.HasValue).ToList();
        var average = graded.Count == 0 ? 0 : Math.Round(graded.Average(submission => (double)submission.Score!.Value), 1);
        var passRate = graded.Count == 0 ? 0 : Math.Round(graded.Count(submission => submission.Score >= assignment.PassingMarks) * 100d / graded.Count, 1);
        var late = submissions.Count(submission => submission.IsLate);
        var pending = submissions.Count(submission =>
            submission.Status is AssignmentSubmissionStatus.Submitted
                or AssignmentSubmissionStatus.Late
                or AssignmentSubmissionStatus.UnderReview);
        return Ok(new AssignmentAnalytics(submissions.Count, graded.Count, pending, late,
            average, passRate, assignment.MaxScore, assignment.PassingMarks));
    }

    [HttpGet("{assignmentId:guid}/export")]
    public async Task<IActionResult> ExportSubmissions(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.AsNoTracking()
            .Include(item => item.Course)
            .Include(item => item.Submissions).ThenInclude(submission => submission.Student)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.Course)) return Forbid();
        var rows = new List<string[]>
        {
            new[] { "Student", "Email", "Attempt", "Status", "Late", "Score", "MaxScore", "Feedback", "SubmittedAtUtc", "ReviewedAtUtc" }
        };
        foreach (var submission in assignment.Submissions.Where(submission => submission.Status != AssignmentSubmissionStatus.Draft)
            .OrderBy(submission => submission.Student.LastName).ThenBy(submission => submission.Student.FirstName)
            .ThenBy(submission => submission.AttemptNumber))
        {
            rows.Add(new[]
            {
                $"{submission.Student.FirstName} {submission.Student.LastName}".Trim(),
                submission.Student.Email,
                submission.AttemptNumber.ToString(),
                submission.Status.ToString(),
                submission.IsLate.ToString(),
                submission.Score?.ToString() ?? "",
                assignment.MaxScore.ToString(),
                submission.Feedback ?? "",
                submission.SubmittedAtUtc.ToString("O"),
                submission.ReviewedAtUtc?.ToString("O") ?? ""
            });
        }
        var csv = new StringBuilder();
        foreach (var row in rows)
            csv.AppendLine(string.Join(",", row.Select(Csv)));
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"{assignment.Title}-submissions.csv");
    }

    [HttpGet("{assignmentId:guid}/submissions")]
    public async Task<IActionResult> GetSubmissions(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.CourseAssignments.AsNoTracking()
            .Where(item => item.Id == assignmentId && item.CourseId == courseId)
            .Select(item => new { item.Id, item.Course.InstructorUserId })
            .SingleOrDefaultAsync(cancellationToken);
        if (assignment is null) return NotFound();
        if (!CanManageCourse(assignment.InstructorUserId)) return Forbid();

        var submissions = await dbContext.AssignmentSubmissions.AsNoTracking()
            .Where(item => item.AssignmentId == assignmentId && item.Status != AssignmentSubmissionStatus.Draft)
            .OrderBy(item => item.Student.LastName).ThenBy(item => item.Student.FirstName)
            .ThenBy(item => item.AttemptNumber)
            .Select(item => new SubmissionResponse(item.Id, item.StudentUserId, item.Student.FirstName,
                item.Student.LastName, item.Student.Email, item.AttemptNumber, item.Text, item.ExternalUrl,
                item.Status.ToString(), item.IsLate, item.Score, item.Feedback, item.RubricScoresJson,
                item.SubmittedAtUtc, item.ReviewedAtUtc,
                item.Attachments.Select(a => new AttachmentDto(a.Id, a.FileName, a.ContentType, a.SizeBytes)).ToList()))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(submissions);
    }

    [HttpPut("{assignmentId:guid}/submissions/{submissionId:guid}/review")]
    public async Task<IActionResult> ReviewSubmission(Guid courseId, Guid assignmentId, Guid submissionId,
        ReviewRequest request, CancellationToken cancellationToken)
    {
        var submission = await dbContext.AssignmentSubmissions
            .Include(item => item.Assignment).ThenInclude(assignment => assignment.Course)
            .SingleOrDefaultAsync(item => item.Id == submissionId && item.AssignmentId == assignmentId
                && item.Assignment.CourseId == courseId, cancellationToken);
        if (submission is null) return NotFound();
        if (!CanManageCourse(submission.Assignment.Course)) return Forbid();

        var status = request.Status switch
        {
            "UnderReview" => AssignmentSubmissionStatus.UnderReview,
            "Graded" => AssignmentSubmissionStatus.Graded,
            "ReturnedForRevision" => AssignmentSubmissionStatus.ReturnedForRevision,
            "Rejected" => AssignmentSubmissionStatus.Rejected,
            _ => (AssignmentSubmissionStatus?)null
        };
        if (status is null)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Choose a valid review status." });
        if ((status == AssignmentSubmissionStatus.Graded && !request.Score.HasValue) ||
            (status != AssignmentSubmissionStatus.Graded && request.Score.HasValue))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A score is required only when grading a submission." });
        if (request.Score > submission.Assignment.MaxScore)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The score cannot exceed the assignment maximum." });
        if ((status is AssignmentSubmissionStatus.ReturnedForRevision or AssignmentSubmissionStatus.Rejected)
            && string.IsNullOrWhiteSpace(request.Feedback))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Feedback is required when returning or rejecting work." });

        var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(reviewerId, out var parsedReviewerId)) return Unauthorized();
        var shouldNotifyStudent = submission.Status != status.Value || submission.Score != request.Score
            || submission.Feedback != NormalizeOptional(request.Feedback);
        submission.Status = status.Value;
        submission.Score = request.Score;
        submission.Feedback = NormalizeOptional(request.Feedback);
        submission.RubricScoresJson = request.RubricScores is not null ? JsonSerializer.Serialize(request.RubricScores) : null;
        submission.ReviewedAtUtc = DateTimeOffset.UtcNow;
        submission.ReviewerUserId = parsedReviewerId;
        if (shouldNotifyStudent && submission.StudentUserId != parsedReviewerId)
        {
            var notificationTitle = status.Value switch
            {
                AssignmentSubmissionStatus.Graded => "Assignment graded",
                AssignmentSubmissionStatus.ReturnedForRevision => "Assignment returned for revision",
                AssignmentSubmissionStatus.Rejected => "Assignment submission rejected",
                _ => "Assignment review updated"
            };
            var notificationMessage = status.Value == AssignmentSubmissionStatus.Graded
                ? $"Your submission for {submission.Assignment.Title} was graded: {request.Score}/{submission.Assignment.MaxScore}."
                : $"Your submission for {submission.Assignment.Title} was reviewed.";
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(), RecipientUserId = submission.StudentUserId,
                Type = $"Assignment{status.Value}", Title = notificationTitle,
                Message = notificationMessage,
                Link = $"/student/courses/{courseId}", CreatedAtUtc = submission.ReviewedAtUtc.Value
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new ReviewResponse(submission.Id, submission.Status.ToString(), submission.Score,
            submission.Feedback, submission.ReviewedAtUtc.Value));
    }

    private bool CanManageCourse(Course course) => CanManageCourse(course.InstructorUserId);

    private bool CanManageCourse(Guid? instructorUserId)
    {
        if (User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)) return true;
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(rawUserId, out var userId) && instructorUserId == userId;
    }

    private static bool CanEditAssignments(Course course) => !course.IsEditLocked && course.Status is not (CourseStatus.Published or CourseStatus.Archived);

    private BadRequestObjectResult BadValidation(string message) =>
        BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = message });

    private static string Csv(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return escaped.Contains(',') || escaped.Contains('"') || escaped.Contains('\n')
            ? "\"" + escaped + "\"" : escaped;
    }

    private ConflictObjectResult ContentLocked() => Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Assignments can only be changed while a course is a draft or has been returned for revision."
    });

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeFileTypes(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "pdf,docx,doc,png,jpg,jpeg";
        return string.Join(",", value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => v.TrimStart('.').ToLowerInvariant()).Distinct());
    }

    private static string? SerializeReferences(IReadOnlyCollection<ReferenceAttachmentDto>? references)
    {
        if (references is null || references.Count == 0) return null;
        return JsonSerializer.Serialize(references.Select(r => new { name = r.Name, url = r.Url }));
    }

    private static string? SerializeRubric(IReadOnlyCollection<RubricCriterionDto>? rubric)
    {
        if (rubric is null || rubric.Count == 0) return null;
        return JsonSerializer.Serialize(rubric.Select(r => new
        {
            id = string.IsNullOrWhiteSpace(r.Id) ? Guid.NewGuid().ToString("N") : r.Id,
            title = r.Title,
            description = r.Description,
            maxPoints = r.MaxPoints
        }));
    }

    private static AssignmentResponse ToResponse(CourseAssignment assignment, int submissionCount, int groupCount = 0) =>
        new(assignment.Id, assignment.Title, assignment.Description, assignment.Instructions,
            assignment.SectionId, assignment.LessonId, assignment.MaxScore, assignment.PassingMarks,
            assignment.StartsAtUtc, assignment.DueAtUtc, assignment.LateSubmissionPolicy,
            assignment.ResubmissionPolicy, assignment.AllowLateSubmissions, assignment.AllowResubmissions,
            assignment.AllowedFileTypes, assignment.MaxUploadSizeMb, assignment.ReferenceAttachments,
            assignment.RubricJson, assignment.AllowExternalLink,
            assignment.GroupMode, assignment.GroupMaxSize, assignment.AllowStudentGroupFormation,
            assignment.GroupFormationDeadlineUtc,
            submissionCount);

    public sealed record ReferenceAttachmentDto(string Name, string Url);

    public sealed record RubricCriterionDto(string? Id, string Title, string? Description, decimal MaxPoints);

    public sealed record ReviewRequest(
        [Required] string Status,
        int? Score,
        [StringLength(4000)] string? Feedback,
        IReadOnlyDictionary<string, decimal>? RubricScores);

    public sealed record AssignmentRequest(
        [Required, StringLength(180, MinimumLength = 2)] string Title,
        [StringLength(4000)] string? Description,
        [Required, StringLength(10000, MinimumLength = 2)] string Instructions,
        Guid? SectionId,
        Guid? LessonId,
        [Range(1, 10000)] int MaxScore,
        [Range(0, 10000)] int PassingMarks,
        DateTimeOffset? StartsAtUtc,
        DateTimeOffset? DueAtUtc,
        [StringLength(2000)] string? LateSubmissionPolicy,
        [StringLength(2000)] string? ResubmissionPolicy,
        bool AllowLateSubmissions,
        bool AllowResubmissions,
        [StringLength(500)] string? AllowedFileTypes,
        [Range(1, 100)] int MaxUploadSizeMb,
        IReadOnlyCollection<ReferenceAttachmentDto>? ReferenceAttachments,
        IReadOnlyCollection<RubricCriterionDto>? Rubric,
        bool AllowExternalLink,
        AssignmentGroupMode GroupMode = AssignmentGroupMode.Individual,
        [Range(1, 20)] int GroupMaxSize = 4,
        bool AllowStudentGroupFormation = true,
        DateTimeOffset? GroupFormationDeadlineUtc = null);

    public sealed record AssignmentListResponse(bool CanEdit, IReadOnlyCollection<AssignmentResponse> Assignments);

    public sealed record AssignmentResponse(Guid Id, string Title, string Description, string Instructions,
        Guid? SectionId, Guid? LessonId, int MaxScore, int PassingMarks, DateTimeOffset? StartsAtUtc,
        DateTimeOffset? DueAtUtc, string? LateSubmissionPolicy, string? ResubmissionPolicy,
        bool AllowLateSubmissions, bool AllowResubmissions, string AllowedFileTypes, int MaxUploadSizeMb,
        string? ReferenceAttachments, string? RubricJson, bool AllowExternalLink,
        AssignmentGroupMode GroupMode, int GroupMaxSize, bool AllowStudentGroupFormation,
        DateTimeOffset? GroupFormationDeadlineUtc,
        int SubmissionCount);

    public sealed record AttachmentDto(Guid Id, string FileName, string ContentType, long SizeBytes);

    public sealed record SubmissionResponse(Guid Id, Guid StudentUserId, string FirstName, string LastName,
        string Email, int AttemptNumber, string Text, string? ExternalUrl, string Status, bool IsLate,
        int? Score, string? Feedback, string? RubricScoresJson, DateTimeOffset SubmittedAtUtc,
        DateTimeOffset? ReviewedAtUtc, IReadOnlyCollection<AttachmentDto> Attachments);

    public sealed record ReviewResponse(Guid Id, string Status, int? Score, string? Feedback, DateTimeOffset ReviewedAtUtc);
    public sealed record DuplicateAssignmentRequest([StringLength(180)] string? Title);
    public sealed record AssignmentTemplateRequest(
        [Required, StringLength(180)] string Name,
        [StringLength(4000)] string? Description,
        [Required, StringLength(10000)] string Instructions,
        [StringLength(40)] string AssignmentType,
        [Range(1, 10000)] int MaxScore,
        [Range(0, 10000)] int PassingMarks,
        bool AllowLateSubmissions,
        bool AllowResubmissions,
        [StringLength(500)] string? AllowedFileTypes,
        [Range(1, 100)] int MaxUploadSizeMb,
        IReadOnlyCollection<ReferenceAttachmentDto>? ReferenceAttachments,
        IReadOnlyCollection<RubricCriterionDto>? Rubric,
        bool AllowExternalLink,
        AssignmentGroupMode GroupMode,
        [Range(1, 20)] int GroupMaxSize,
        bool AllowStudentGroupFormation);
    public sealed record AssignmentTemplateResponse(Guid Id, string Name, string Description,
        string Instructions, string AssignmentType, int MaxScore, int PassingMarks,
        bool AllowLateSubmissions, bool AllowResubmissions, string AllowedFileTypes,
        int MaxUploadSizeMb, string? ReferenceAttachmentsJson, string? RubricJson,
        bool AllowExternalLink, string GroupMode, int GroupMaxSize,
        bool AllowStudentGroupFormation, bool IsSystemTemplate);
    public sealed record AssignmentAnalytics(int TotalSubmissions, int GradedSubmissions,
        int PendingGrading, int LateSubmissions, double AverageScore, double PassRate,
        int MaxScore, int PassingMarks);
    public sealed record InstructorAssignmentSummary(Guid Id, string Title, Guid CourseId,
        string CourseTitle, string Status, int MaxScore, DateTimeOffset? DueAtUtc,
        int SubmissionCount, int PendingGrading, int GradedSubmissions, int LateSubmissions,
        double AverageScore, DateTimeOffset UpdatedAtUtc);
    public sealed record InstructorAssignmentPage(IReadOnlyCollection<InstructorAssignmentSummary> Items,
        int Page, int PageSize, int TotalCount);
    public sealed record InstructorAssignmentDashboard(int TotalAssignments, int PublishedAssignments,
        int DraftAssignments, int ActiveAssignments, int TotalSubmissions, int PendingGrading,
        int GradedSubmissions, int LateSubmissions, double AverageScore,
        IReadOnlyCollection<InstructorAssignmentSummary> Recent);
}