using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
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

    private static bool CanEditAssignments(Course course) => course.Status is CourseStatus.Draft or CourseStatus.Rejected;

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
}