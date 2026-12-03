using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/assignments/{assignmentId:guid}/groups")]
[Authorize]
public sealed class AssignmentGroupController(ApplicationDbContext dbContext) : ControllerBase
{
    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;

    private async Task<bool> CanManageCourseAsync(Guid courseId, Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return false;
        return await dbContext.InstructorCourseAssignments.AnyAsync(
            a => a.InstructorProfileId == profile.Id && a.CourseId == courseId, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> ListGroups(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var assignment = await dbContext.CourseAssignments.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == assignmentId && a.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();

        var groups = await dbContext.AssignmentGroups.AsNoTracking()
            .Where(g => g.AssignmentId == assignmentId)
            .Include(g => g.Memberships).ThenInclude(m => m.Student)
            .OrderBy(g => g.Name)
            .Select(g => new GroupResponse(
                g.Id,
                g.Name,
                g.Description,
                g.MaxMembers,
                g.Memberships.Select(m => new GroupMemberResponse(
                    m.StudentUserId,
                    m.Student.FirstName + " " + m.Student.LastName,
                    m.Student.Email,
                    m.IsLeader,
                    m.JoinedAtUtc)).ToList(),
                g.CreatedAtUtc,
                g.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(groups);
    }

    [HttpGet("{groupId:guid}")]
    public async Task<IActionResult> GetGroup(Guid courseId, Guid assignmentId, Guid groupId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var group = await dbContext.AssignmentGroups.AsNoTracking()
            .Include(g => g.Memberships).ThenInclude(m => m.Student)
            .SingleOrDefaultAsync(g => g.Id == groupId && g.AssignmentId == assignmentId, cancellationToken);
        if (group is null) return NotFound();

        return Ok(new GroupResponse(
            group.Id,
            group.Name,
            group.Description,
            group.MaxMembers,
            group.Memberships.Select(m => new GroupMemberResponse(
                m.StudentUserId,
                m.Student.FirstName + " " + m.Student.LastName,
                m.Student.Email,
                m.IsLeader,
                m.JoinedAtUtc)).ToList(),
            group.CreatedAtUtc,
            group.UpdatedAtUtc));
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup(Guid courseId, Guid assignmentId, [FromBody] CreateGroupRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var assignment = await dbContext.CourseAssignments
            .SingleOrDefaultAsync(a => a.Id == assignmentId && a.CourseId == courseId, cancellationToken);
        if (assignment is null) return NotFound();
        if (assignment.GroupMode != AssignmentGroupMode.Group)
            return BadRequest(new ProblemDetails { Status = 400, Title = "This assignment is not configured for group work." });

        if (await dbContext.AssignmentGroups.AnyAsync(g => g.AssignmentId == assignmentId && g.Name == request.Name.Trim(), cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A group with this name already exists." });

        var group = new AssignmentGroup
        {
            Id = Guid.NewGuid(),
            AssignmentId = assignmentId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            MaxMembers = request.MaxMembers is > 0 and <= 20 ? request.MaxMembers.Value : assignment.GroupMaxSize
        };
        dbContext.AssignmentGroups.Add(group);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetGroup), new { courseId, assignmentId, groupId = group.Id }, new { group.Id });
    }

    [HttpPut("{groupId:guid}")]
    public async Task<IActionResult> UpdateGroup(Guid courseId, Guid assignmentId, Guid groupId, [FromBody] UpdateGroupRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var group = await dbContext.AssignmentGroups
            .SingleOrDefaultAsync(g => g.Id == groupId && g.AssignmentId == assignmentId, cancellationToken);
        if (group is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Name) && request.Name.Trim() != group.Name)
        {
            if (await dbContext.AssignmentGroups.AnyAsync(g => g.AssignmentId == assignmentId && g.Name == request.Name.Trim(), cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A group with this name already exists." });
            group.Name = request.Name.Trim();
        }

        group.Description = request.Description?.Trim();
        if (request.MaxMembers is > 0 and <= 20) group.MaxMembers = request.MaxMembers.Value;
        group.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{groupId:guid}")]
    public async Task<IActionResult> DeleteGroup(Guid courseId, Guid assignmentId, Guid groupId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var group = await dbContext.AssignmentGroups
            .Include(g => g.Memberships)
            .SingleOrDefaultAsync(g => g.Id == groupId && g.AssignmentId == assignmentId, cancellationToken);
        if (group is null) return NotFound();

        if (group.Memberships.Count > 0)
            return Conflict(new ProblemDetails { Status = 409, Title = "Cannot delete a group with members. Remove all members first." });

        dbContext.AssignmentGroups.Remove(group);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{groupId:guid}/members")]
    public async Task<IActionResult> AddMember(Guid courseId, Guid assignmentId, Guid groupId, [FromBody] AddMemberRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var group = await dbContext.AssignmentGroups
            .Include(g => g.Memberships)
            .SingleOrDefaultAsync(g => g.Id == groupId && g.AssignmentId == assignmentId, cancellationToken);
        if (group is null) return NotFound();

        if (group.Memberships.Count >= group.MaxMembers)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Group is at maximum capacity." });

        var student = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == request.StudentUserId, cancellationToken);
        if (student is null) return NotFound(new ProblemDetails { Status = 404, Title = "Student not found." });

        if (group.Memberships.Any(m => m.StudentUserId == request.StudentUserId))
            return Conflict(new ProblemDetails { Status = 409, Title = "Student is already a member of this group." });

        var existingMembership = await dbContext.GroupMemberships
            .Include(m => m.Group).ThenInclude(g => g.Assignment)
            .SingleOrDefaultAsync(m => m.StudentUserId == request.StudentUserId && m.Group.AssignmentId == assignmentId, cancellationToken);
        if (existingMembership is not null)
            return Conflict(new ProblemDetails { Status = 409, Title = "Student is already a member of another group for this assignment." });

        var membership = new GroupMembership
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            StudentUserId = request.StudentUserId,
            IsLeader = request.IsLeader
        };
        dbContext.GroupMemberships.Add(membership);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetGroup), new { courseId, assignmentId, groupId }, new { membership.Id });
    }

    [HttpDelete("{groupId:guid}/members/{studentUserId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid courseId, Guid assignmentId, Guid groupId, Guid studentUserId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var membership = await dbContext.GroupMemberships
            .Include(m => m.Group).ThenInclude(g => g.Assignment)
            .SingleOrDefaultAsync(m => m.GroupId == groupId && m.StudentUserId == studentUserId && m.Group.AssignmentId == assignmentId, cancellationToken);
        if (membership is null) return NotFound();

        dbContext.GroupMemberships.Remove(membership);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{groupId:guid}/members/{studentUserId:guid}/leader")]
    public async Task<IActionResult> SetLeader(Guid courseId, Guid assignmentId, Guid groupId, Guid studentUserId, [FromBody] bool isLeader, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var membership = await dbContext.GroupMemberships
            .Include(m => m.Group).ThenInclude(g => g.Assignment)
            .SingleOrDefaultAsync(m => m.GroupId == groupId && m.StudentUserId == studentUserId && m.Group.AssignmentId == assignmentId, cancellationToken);
        if (membership is null) return NotFound();

        membership.IsLeader = isLeader;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("available-students")]
    public async Task<IActionResult> GetAvailableStudents(Guid courseId, Guid assignmentId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var enrolledStudents = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
            .Select(e => e.StudentUserId)
            .ToListAsync(cancellationToken);

        var assignedStudentIds = await dbContext.GroupMemberships
            .Include(m => m.Group).ThenInclude(g => g.Assignment)
            .Where(m => m.Group.AssignmentId == assignmentId)
            .Select(m => m.StudentUserId)
            .ToListAsync(cancellationToken);

        var availableIds = enrolledStudents.Except(assignedStudentIds).ToList();

        var students = await dbContext.Users.AsNoTracking()
            .Where(u => availableIds.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName, u.Email })
            .ToListAsync(cancellationToken);

        return Ok(students);
    }
}

public sealed record CreateGroupRequest(
    [Required, StringLength(180, MinimumLength = 1)] string Name,
    [StringLength(2000)] string? Description,
    [Range(1, 20)] int? MaxMembers);

public sealed record UpdateGroupRequest(
    [StringLength(180, MinimumLength = 1)] string? Name,
    [StringLength(2000)] string? Description,
    [Range(1, 20)] int? MaxMembers);

public sealed record AddMemberRequest(
    [Required] Guid StudentUserId,
    bool IsLeader = false);

public sealed record GroupResponse(
    Guid Id,
    string Name,
    string? Description,
    int MaxMembers,
    IReadOnlyList<GroupMemberResponse> Members,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record GroupMemberResponse(
    Guid StudentUserId,
    string StudentName,
    string StudentEmail,
    bool IsLeader,
    DateTimeOffset JoinedAtUtc);