using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/learning/assignments")]
[Authorize]
public sealed class StudentAssignmentDashboardController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var courseIds = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId
                && enrollment.Course.Status == CourseStatus.Published)
            .Select(enrollment => enrollment.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (courseIds.Count == 0)
        {
            Response.Headers.CacheControl = "no-store";
            return Ok(Array.Empty<StudentAssignmentDashboardResponse>());
        }

        var assignments = await dbContext.CourseAssignments.AsNoTracking()
            .Include(assignment => assignment.Course)
            .Where(assignment => courseIds.Contains(assignment.CourseId)
                && assignment.Course.Status == CourseStatus.Published)
            .ToListAsync(cancellationToken);

        var assignmentIds = assignments.Select(assignment => assignment.Id).ToArray();
        var submissions = await dbContext.AssignmentSubmissions.AsNoTracking()
            .Where(submission => submission.StudentUserId == studentId
                && assignmentIds.Contains(submission.AssignmentId))
            .OrderBy(submission => submission.AttemptNumber)
            .ToListAsync(cancellationToken);

        var latestByAssignment = submissions
            .GroupBy(submission => submission.AssignmentId)
            .ToDictionary(group => group.Key, group => group.OrderBy(submission => submission.AttemptNumber).Last());

        // Get student's group memberships for group assignments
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

        var now = DateTimeOffset.UtcNow;
        var response = assignments.Select(assignment =>
        {
            latestByAssignment.TryGetValue(assignment.Id, out var latest);
            var deadlinePassed = assignment.DueAtUtc.HasValue && now > assignment.DueAtUtc.Value;
            var hasCompletedReview = latest?.Status is AssignmentSubmissionStatus.Graded
                or AssignmentSubmissionStatus.ReturnedForRevision
                or AssignmentSubmissionStatus.Rejected;
            var canSubmit = latest is null
                || assignment.AllowResubmissions && hasCompletedReview;

            if (deadlinePassed && !assignment.AllowLateSubmissions)
                canSubmit = false;

            var groupId = groupMemberships.GetValueOrDefault(assignment.Id);
            // For group assignments, only allow submit if student has a group
            if (assignment.GroupMode == AssignmentGroupMode.Group && !groupId.HasValue)
                canSubmit = false;

            return new StudentAssignmentDashboardResponse(
                assignment.Id,
                assignment.CourseId,
                assignment.Course.Title,
                assignment.Title,
                assignment.DueAtUtc,
                latest?.Status.ToString() ?? "NotStarted",
                latest?.Score,
                assignment.MaxScore,
                latest?.IsLate ?? false,
                deadlinePassed,
                canSubmit,
                assignment.AllowLateSubmissions,
                assignment.AllowResubmissions,
                latest?.SubmittedAtUtc,
                assignment.GroupMode,
                groupId);
        })
            .OrderBy(item => item.DueAtUtc == null)
            .ThenBy(item => item.DueAtUtc)
            .ThenBy(item => item.CourseTitle)
            .ThenBy(item => item.Title)
            .ToArray();

        Response.Headers.CacheControl = "no-store";
        return Ok(response);
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    public sealed record StudentAssignmentDashboardResponse(
        Guid AssignmentId,
        Guid CourseId,
        string CourseTitle,
        string Title,
        DateTimeOffset? DueAtUtc,
        string Status,
        int? Score,
        int MaxScore,
        bool IsLate,
        bool DeadlinePassed,
        bool CanSubmit,
        bool AllowLateSubmissions,
        bool AllowResubmissions,
        DateTimeOffset? LastSubmittedAtUtc,
        AssignmentGroupMode GroupMode,
        Guid? GroupId);
}
