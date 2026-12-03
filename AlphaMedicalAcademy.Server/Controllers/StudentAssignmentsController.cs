using System.Data;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/learning/courses/{courseId:guid}/assignments")]
[Authorize]
public sealed class StudentAssignmentsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAssignments(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (!await HasAccessAsync(studentId, courseId, cancellationToken)) return NotFound();

        var assignments = await dbContext.CourseAssignments.AsNoTracking()
            .Where(item => item.CourseId == courseId)
            .OrderBy(item => item.DueAtUtc == null).ThenBy(item => item.DueAtUtc).ThenBy(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        // Get student's group memberships for group assignments in this course
        var groupAssignments = assignments.Where(a => a.GroupMode == AssignmentGroupMode.Group).Select(a => a.Id).ToList();
        var groupMemberships = new Dictionary<Guid, Guid?>();
        if (groupAssignments.Count > 0)
        {
            var memberships = await dbContext.GroupMemberships.AsNoTracking()
                .Include(m => m.Group)
                .Where(m => m.StudentUserId == studentId && groupAssignments.Contains(m.Group.AssignmentId))
                .Select(m => new { m.Group.AssignmentId, m.GroupId })
                .ToListAsync(cancellationToken);
            foreach (var m in memberships)
            {
                groupMemberships[m.AssignmentId] = m.GroupId;
            }
        }

        var submissionRows = await dbContext.AssignmentSubmissions.AsNoTracking()
            .Where(item => item.StudentUserId == studentId && item.Assignment.CourseId == courseId)
            .OrderBy(item => item.AttemptNumber)
            .Select(item => new
            {
                item.AssignmentId,
                Submission = new StudentSubmissionResponse(item.Id, item.AttemptNumber, item.Text, item.ExternalUrl,
                    item.Status.ToString(), item.IsLate, item.Score, item.Feedback, item.RubricScoresJson,
                    item.SubmittedAtUtc, item.ReviewedAtUtc,
                    item.Attachments.Select(a => new AttachmentDto(a.Id, a.FileName, a.ContentType, a.SizeBytes)).ToList(),
                    item.GroupId)
            })
            .ToListAsync(cancellationToken);
        var submissionsByAssignment = submissionRows.GroupBy(item => item.AssignmentId)
            .ToDictionary(group => group.Key, group => group.Select(item => item.Submission)
                .OrderBy(item => item.AttemptNumber).ToArray());

        var now = DateTimeOffset.UtcNow;
        var response = assignments.Select(assignment =>
        {
            var history = submissionsByAssignment.GetValueOrDefault(assignment.Id) ?? [];
            var latest = history.LastOrDefault();
            var deadlinePassed = assignment.DueAtUtc.HasValue && now > assignment.DueAtUtc.Value;
            var hasCompletedReview = latest?.Status is "Graded" or "ReturnedForRevision" or "Rejected";
            var draft = history.FirstOrDefault(s => s.Status == "Draft");
            var mayResubmit = latest is null || draft is not null || assignment.AllowResubmissions && hasCompletedReview;
            var notStarted = latest is null;

            // For group assignments, only the group leader (or any member if no leader) can submit
            var groupId = groupMemberships.GetValueOrDefault(assignment.Id);
            var canSubmitForGroup = assignment.GroupMode == AssignmentGroupMode.Individual
                ? mayResubmit && (!deadlinePassed || assignment.AllowLateSubmissions)
                : groupId.HasValue && mayResubmit && (!deadlinePassed || assignment.AllowLateSubmissions);

            return new StudentAssignmentResponse(assignment.Id, assignment.Title, assignment.Description,
                assignment.Instructions, assignment.SectionId, assignment.LessonId, assignment.MaxScore,
                assignment.PassingMarks, assignment.StartsAtUtc, assignment.DueAtUtc,
                assignment.LateSubmissionPolicy, assignment.ResubmissionPolicy, assignment.AllowLateSubmissions,
                assignment.AllowResubmissions, assignment.AllowedFileTypes, assignment.MaxUploadSizeMb,
                assignment.ReferenceAttachments, assignment.RubricJson, assignment.AllowExternalLink,
                assignment.GroupMode, groupId,
                notStarted ? "NotStarted" : latest!.Status, history,
                canSubmitForGroup, deadlinePassed);
        }).ToArray();
        Response.Headers.CacheControl = "no-store";
        return Ok(response);
    }

    [HttpPost("{assignmentId:guid}/draft")]
    public async Task<IActionResult> SaveDraft(Guid courseId, Guid assignmentId, DraftRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (!await HasAccessAsync(studentId, courseId, cancellationToken)) return NotFound();
        var assignment = await dbContext.CourseAssignments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();

        // For group assignments, get the student's group
        Guid? groupId = null;
        if (assignment.GroupMode == AssignmentGroupMode.Group)
        {
            var membership = await dbContext.GroupMemberships.AsNoTracking()
                .Include(m => m.Group)
                .SingleOrDefaultAsync(m => m.StudentUserId == studentId && m.Group.AssignmentId == assignmentId, cancellationToken);
            if (membership is null)
                return Forbid();
            groupId = membership.GroupId;
        }

        var existingDraft = await dbContext.AssignmentSubmissions
            .Where(item => item.AssignmentId == assignmentId && item.StudentUserId == studentId
                && item.Status == AssignmentSubmissionStatus.Draft)
            .OrderByDescending(item => item.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingDraft is not null)
        {
            existingDraft.Text = request.Text?.Trim() ?? string.Empty;
            existingDraft.ExternalUrl = NormalizeOptional(request.ExternalUrl);
            await dbContext.SaveChangesAsync(cancellationToken);
            return Ok(ToSubmissionResponse(existingDraft));
        }

        var latest = await dbContext.AssignmentSubmissions
            .Where(item => item.AssignmentId == assignmentId && item.StudentUserId == studentId)
            .OrderByDescending(item => item.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken);
        var hasCompletedReview = latest?.Status is AssignmentSubmissionStatus.Graded
            or AssignmentSubmissionStatus.ReturnedForRevision or AssignmentSubmissionStatus.Rejected;
        if (latest is not null && !(assignment.AllowResubmissions && hasCompletedReview))
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "A submission is already awaiting review, or resubmissions are not allowed."
            });

        var draft = new AssignmentSubmission
        {
            Id = Guid.NewGuid(),
            AssignmentId = assignmentId,
            StudentUserId = studentId,
            GroupId = groupId,
            AttemptNumber = (latest?.AttemptNumber ?? 0) + 1,
            Text = request.Text?.Trim() ?? string.Empty,
            ExternalUrl = NormalizeOptional(request.ExternalUrl),
            Status = AssignmentSubmissionStatus.Draft,
            SubmittedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.AssignmentSubmissions.Add(draft);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToSubmissionResponse(draft));
    }

    [HttpPost("{assignmentId:guid}/submissions")]
    public async Task<IActionResult> Submit(Guid courseId, Guid assignmentId, SubmissionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (!await HasAccessAsync(studentId, courseId, cancellationToken)) return NotFound();
        var assignment = await dbContext.CourseAssignments.AsNoTracking().Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == assignmentId && item.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();

        // For group assignments, get the student's group
        Guid? groupId = null;
        if (assignment.GroupMode == AssignmentGroupMode.Group)
        {
            var membership = await dbContext.GroupMemberships.AsNoTracking()
                .Include(m => m.Group)
                .SingleOrDefaultAsync(m => m.StudentUserId == studentId && m.Group.AssignmentId == assignmentId, cancellationToken);
            if (membership is null)
                return Forbid();
            groupId = membership.GroupId;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        
        // For group assignments, check submissions at group level
        var submissionQuery = dbContext.AssignmentSubmissions
            .Where(item => item.AssignmentId == assignmentId);
        
        if (assignment.GroupMode == AssignmentGroupMode.Group && groupId.HasValue)
        {
            submissionQuery = submissionQuery.Where(item => item.GroupId == groupId.Value);
        }
        else
        {
            submissionQuery = submissionQuery.Where(item => item.StudentUserId == studentId);
        }

        var latest = await submissionQuery
            .OrderByDescending(item => item.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken);
        
        var hasCompletedReview = latest?.Status is AssignmentSubmissionStatus.Graded
            or AssignmentSubmissionStatus.ReturnedForRevision or AssignmentSubmissionStatus.Rejected;
        var existingDraft = latest?.Status == AssignmentSubmissionStatus.Draft ? latest : null;
        var canResubmit = latest is null || existingDraft is not null
            || assignment.AllowResubmissions && hasCompletedReview;
        if (!canResubmit)
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "A submission is already awaiting review, or resubmissions are not allowed."
            });

        var now = DateTimeOffset.UtcNow;
        if (assignment.StartsAtUtc.HasValue && now < assignment.StartsAtUtc.Value)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The assignment is not yet open for submissions." });
        var isLate = assignment.DueAtUtc.HasValue && now > assignment.DueAtUtc.Value;
        if (isLate && !assignment.AllowLateSubmissions)
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The submission deadline has passed."
            });

        AssignmentSubmission submission;
        if (existingDraft is not null)
        {
            submission = existingDraft;
            submission.Text = request.Text?.Trim() ?? string.Empty;
            submission.ExternalUrl = NormalizeOptional(request.ExternalUrl);
        }
        else
        {
            submission = new AssignmentSubmission
            {
                Id = Guid.NewGuid(),
                AssignmentId = assignmentId,
                StudentUserId = studentId,
                GroupId = groupId,
                AttemptNumber = (latest?.AttemptNumber ?? 0) + 1,
                Text = request.Text?.Trim() ?? string.Empty,
                ExternalUrl = NormalizeOptional(request.ExternalUrl),
                SubmittedAtUtc = now
            };
            dbContext.AssignmentSubmissions.Add(submission);
        }

        submission.IsLate = isLate;
        submission.Status = isLate ? AssignmentSubmissionStatus.Late : AssignmentSubmissionStatus.Submitted;
        submission.SubmittedAtUtc = now;

        // Attach any newly uploaded attachment ids that are not yet linked.
        if (request.AttachmentIds is not null && request.AttachmentIds.Count > 0)
        {
            var linked = await dbContext.AssignmentAttachments
                .Where(a => a.SubmissionId == submission.Id)
                .Select(a => a.Id)
                .ToListAsync(cancellationToken);
            var toLink = await dbContext.AssignmentAttachments
                .Where(a => request.AttachmentIds.Contains(a.Id) && !linked.Contains(a.Id))
                .ToListAsync(cancellationToken);
            foreach (var attachment in toLink)
            {
                if (attachment.SubmissionId == Guid.Empty || attachment.SubmissionId == submission.Id)
                    attachment.SubmissionId = submission.Id;
            }
        }

        if (assignment.Course.InstructorUserId is Guid instructorUserId && instructorUserId != studentId)
        {
            var studentName = await dbContext.Users.AsNoTracking()
                .Where(user => user.Id == studentId)
                .Select(user => user.FirstName + " " + user.LastName)
                .SingleAsync(cancellationToken);
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(), RecipientUserId = instructorUserId, Type = "AssignmentSubmitted",
                Title = "New assignment submission",
                Message = $"{studentName} submitted work for {assignment.Title}.",
                Link = $"/instructor/courses/{courseId}/content", CreatedAtUtc = now
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAssignments), new { courseId }, ToSubmissionResponse(submission));
    }

    private async Task<bool> HasAccessAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
        await dbContext.Enrollments.AsNoTracking().AnyAsync(enrollment => enrollment.StudentUserId == studentId
            && enrollment.CourseId == courseId && enrollment.Course.Status == CourseStatus.Published, cancellationToken);

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static StudentSubmissionResponse ToSubmissionResponse(AssignmentSubmission submission) =>
        new(submission.Id, submission.AttemptNumber, submission.Text, submission.ExternalUrl,
            submission.Status.ToString(), submission.IsLate, submission.Score, submission.Feedback,
            submission.RubricScoresJson, submission.SubmittedAtUtc, submission.ReviewedAtUtc,
            submission.Attachments.Select(a => new AttachmentDto(a.Id, a.FileName, a.ContentType, a.SizeBytes)).ToList(),
            submission.GroupId);

    public sealed record DraftRequest([StringLength(20000)] string? Text, [StringLength(2000)] string? ExternalUrl);

    public sealed record SubmissionRequest(
        [StringLength(20000)] string? Text,
        [StringLength(2000)] string? ExternalUrl,
        IReadOnlyCollection<Guid>? AttachmentIds);

    public sealed record AttachmentDto(Guid Id, string FileName, string ContentType, long SizeBytes);

    public sealed record StudentAssignmentResponse(Guid Id, string Title, string Description, string Instructions,
        Guid? SectionId, Guid? LessonId, int MaxScore, int PassingMarks, DateTimeOffset? StartsAtUtc,
        DateTimeOffset? DueAtUtc, string? LateSubmissionPolicy, string? ResubmissionPolicy,
        bool AllowLateSubmissions, bool AllowResubmissions, string AllowedFileTypes, int MaxUploadSizeMb,
        string? ReferenceAttachments, string? RubricJson, bool AllowExternalLink,
        AssignmentGroupMode GroupMode, Guid? GroupId, string Status,
        IReadOnlyCollection<StudentSubmissionResponse> SubmissionHistory, bool CanSubmit, bool IsPastDeadline);

    public sealed record StudentSubmissionResponse(Guid Id, int AttemptNumber, string Text, string? ExternalUrl,
        string Status, bool IsLate, int? Score, string? Feedback, string? RubricScoresJson,
        DateTimeOffset SubmittedAtUtc, DateTimeOffset? ReviewedAtUtc,
        IReadOnlyCollection<AttachmentDto> Attachments, Guid? GroupId);
}