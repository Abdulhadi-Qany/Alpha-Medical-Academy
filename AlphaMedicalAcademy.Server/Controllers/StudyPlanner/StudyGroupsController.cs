using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Data.StudyPlanner;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers.StudyPlanner;

[ApiController]
[Route("api/v1/student/study-groups")]
[Authorize]
public sealed class StudyGroupsController(ApplicationDbContext dbContext, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetGroups(
        [FromQuery] StudyGroupStatus? status,
        [FromQuery] string? subject,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var query = dbContext.StudyGroups.AsNoTracking()
            .Where(g => g.Status != StudyGroupStatus.Archived)
            .Where(g => !g.IsPrivate || g.Members.Any(m => m.UserId == studentId));

        if (status.HasValue)
            query = query.Where(g => g.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(subject))
            query = query.Where(g => g.Subject != null && g.Subject.Contains(subject));

        var total = await query.CountAsync(cancellationToken);
        var groups = await query
            .Include(g => g.Owner)
            .Include(g => g.Members)
            .OrderByDescending(g => g.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(g => new StudyGroupListResponse(
                g.Id,
                g.Name,
                g.Description,
                g.Subject,
                g.CourseId,
                g.Status.ToString(),
                g.MaxMembers,
                g.IsPrivate,
                g.OwnerUserId,
                $"{g.Owner.FirstName} {g.Owner.LastName}",
                g.Members.Count,
                g.CreatedAtUtc,
                g.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<StudyGroupListResponse>(groups, total, page, pageSize));
    }

    [HttpGet("my-groups")]
    public async Task<IActionResult> GetMyGroups(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var groups = await dbContext.StudyGroupMembers.AsNoTracking()
            .Where(m => m.UserId == studentId)
            .Include(m => m.StudyGroup)
                .ThenInclude(g => g.Owner)
            .Include(m => m.StudyGroup)
                .ThenInclude(g => g.Members)
            .Select(m => new StudyGroupListResponse(
                m.StudyGroup.Id,
                m.StudyGroup.Name,
                m.StudyGroup.Description,
                m.StudyGroup.Subject,
                m.StudyGroup.CourseId,
                m.StudyGroup.Status.ToString(),
                m.StudyGroup.MaxMembers,
                m.StudyGroup.IsPrivate,
                m.StudyGroup.OwnerUserId,
                $"{m.StudyGroup.Owner.FirstName} {m.StudyGroup.Owner.LastName}",
                m.StudyGroup.Members.Count,
                m.StudyGroup.CreatedAtUtc,
                m.StudyGroup.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(groups);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetGroup(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var group = await dbContext.StudyGroups.AsNoTracking()
            .Where(g => g.Id == id)
            .Include(g => g.Owner)
            .Include(g => g.Members)
                .ThenInclude(m => m.User)
            .Include(g => g.Posts.OrderByDescending(p => p.CreatedAtUtc).Take(50))
                .ThenInclude(p => p.Author)
            .Include(g => g.Events.OrderBy(e => e.StartsAtUtc))
                .ThenInclude(e => e.Attendees)
            .Select(g => new StudyGroupDetailResponse(
                g.Id,
                g.Name,
                g.Description,
                g.Subject,
                g.CourseId,
                g.Status.ToString(),
                g.MaxMembers,
                g.IsPrivate,
                g.OwnerUserId,
                $"{g.Owner.FirstName} {g.Owner.LastName}",
                g.Members.Select(m => new StudyGroupMemberResponse(
                    m.Id,
                    m.UserId,
                    $"{m.User.FirstName} {m.User.LastName}",
                    m.Role.ToString(),
                    m.JoinedAtUtc)).ToList(),
                g.Posts.Select(p => new StudyGroupPostResponse(
                    p.Id,
                    p.AuthorUserId,
                    $"{p.Author.FirstName} {p.Author.LastName}",
                    p.Content,
                    p.ParentPostId,
                    p.CreatedAtUtc,
                    p.UpdatedAtUtc)).ToList(),
                g.Events.Select(e => new StudyGroupEventResponse(
                    e.Id,
                    e.Title,
                    e.Description,
                    e.StartsAtUtc,
                    e.EndsAtUtc,
                    e.Location,
                    e.IsVirtual,
                    e.MeetingUrl,
                    e.CreatorUserId,
                    e.Attendees.Select(a => new StudyGroupEventAttendeeResponse(
                        a.Id,
                        a.UserId,
                        a.IsAttending,
                        a.RespondedAtUtc)).ToList())).ToList(),
                g.CreatedAtUtc,
                g.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (group is null) return NotFound();
        return Ok(group);
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup([FromBody] CreateStudyGroupRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Group name is required." });
        if (request.MaxMembers < 2 || request.MaxMembers > 50) return BadRequest(new { error = "Max members must be between 2 and 50." });

        var group = new StudyGroup
        {
            OwnerUserId = studentId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? "",
            Subject = request.Subject?.Trim() ?? "",
            CourseId = request.CourseId?.Trim() ?? "",
            MaxMembers = request.MaxMembers,
            IsPrivate = request.IsPrivate,
            Status = StudyGroupStatus.Open
        };

        dbContext.StudyGroups.Add(group);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Add creator as owner
        var member = new StudyGroupMember
        {
            StudyGroupId = group.Id,
            UserId = studentId,
            Role = StudyGroupRole.Owner,
            JoinedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.StudyGroupMembers.Add(member);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new StudyGroupListResponse(
            group.Id,
            group.Name,
            group.Description,
            group.Subject,
            group.CourseId,
            group.Status.ToString(),
            group.MaxMembers,
            group.IsPrivate,
            group.OwnerUserId,
            "", // Owner name will be filled by frontend
            1,
            group.CreatedAtUtc,
            group.UpdatedAtUtc);

        return CreatedAtAction(nameof(GetGroup), new { id = group.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateGroup(Guid id, [FromBody] UpdateStudyGroupRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var group = await dbContext.StudyGroups.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (group is null) return NotFound();

        if (group.OwnerUserId != studentId) return Forbid();

        if (!string.IsNullOrWhiteSpace(request.Name))
            group.Name = request.Name.Trim();

        if (request.Description != null)
            group.Description = request.Description.Trim();

        if (request.Subject != null)
            group.Subject = request.Subject.Trim();

        if (request.CourseId != null)
            group.CourseId = request.CourseId.Trim();

        if (request.MaxMembers.HasValue)
        {
            if (request.MaxMembers < 2 || request.MaxMembers > 50) return BadRequest(new { error = "Max members must be between 2 and 50." });
            group.MaxMembers = request.MaxMembers.Value;
        }

        if (request.IsPrivate.HasValue)
            group.IsPrivate = request.IsPrivate.Value;

        if (request.Status != null && Enum.TryParse<StudyGroupStatus>(request.Status, true, out var status))
            group.Status = status;

        group.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Group updated successfully." });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteGroup(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var group = await dbContext.StudyGroups.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (group is null) return NotFound();

        if (group.OwnerUserId != studentId) return Forbid();

        dbContext.StudyGroups.Remove(group);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/join")]
    public async Task<IActionResult> JoinGroup(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var group = await dbContext.StudyGroups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        if (group is null) return NotFound();

        if (group.Status != StudyGroupStatus.Open) return BadRequest(new { error = "Group is not open for joining." });
        if (group.Members.Count >= group.MaxMembers) return BadRequest(new { error = "Group is full." });
        if (group.Members.Any(m => m.UserId == studentId)) return BadRequest(new { error = "Already a member." });

        var member = new StudyGroupMember
        {
            StudyGroupId = id,
            UserId = studentId,
            Role = StudyGroupRole.Member,
            JoinedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.StudyGroupMembers.Add(member);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Joined group successfully." });
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> LeaveGroup(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var group = await dbContext.StudyGroups.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (group is null) return NotFound();

        if (group.OwnerUserId == studentId) return BadRequest(new { error = "Owner cannot leave. Transfer ownership or delete the group." });

        var member = await dbContext.StudyGroupMembers.FirstOrDefaultAsync(m => m.StudyGroupId == id && m.UserId == studentId, cancellationToken);
        if (member is null) return NotFound(new { error = "Not a member of this group." });

        dbContext.StudyGroupMembers.Remove(member);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Left group successfully." });
    }

    [HttpPost("{id:guid}/posts")]
    public async Task<IActionResult> CreatePost(Guid id, [FromBody] CreatePostRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var group = await dbContext.StudyGroups.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (group is null) return NotFound();

        if (!group.Members.Any(m => m.UserId == studentId)) return Forbid();

        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest(new { error = "Post content is required." });

        var post = new StudyGroupPost
        {
            StudyGroupId = id,
            AuthorUserId = studentId,
            Content = request.Content.Trim(),
            ParentPostId = request.ParentPostId
        };

        dbContext.StudyGroupPosts.Add(post);
        group.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var author = await dbContext.Users.FirstAsync(u => u.Id == studentId, cancellationToken);

        var response = new StudyGroupPostResponse(
            post.Id,
            post.AuthorUserId,
            $"{author.FirstName} {author.LastName}",
            post.Content,
            post.ParentPostId,
            post.CreatedAtUtc,
            post.UpdatedAtUtc);

        return CreatedAtAction(nameof(GetGroup), new { id }, response);
    }

    [HttpPost("{id:guid}/events")]
    public async Task<IActionResult> CreateEvent(Guid id, [FromBody] CreateEventRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var group = await dbContext.StudyGroups.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (group is null) return NotFound();

        if (!group.Members.Any(m => m.UserId == studentId)) return Forbid();

        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest(new { error = "Event title is required." });
        if (request.StartsAtUtc >= request.EndsAtUtc) return BadRequest(new { error = "End time must be after start time." });

        var evt = new StudyGroupEvent
        {
            StudyGroupId = id,
            CreatorUserId = studentId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? "",
            StartsAtUtc = request.StartsAtUtc,
            EndsAtUtc = request.EndsAtUtc,
            Location = request.Location?.Trim() ?? "",
            IsVirtual = request.IsVirtual,
            MeetingUrl = request.MeetingUrl?.Trim() ?? ""
        };

        dbContext.StudyGroupEvents.Add(evt);
        group.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetGroup), new { id }, new { message = "Event created successfully.", eventId = evt.Id });
    }

    [HttpPost("events/{eventId:guid}/rsvp")]
    public async Task<IActionResult> RsvpEvent(Guid eventId, [FromBody] RsvpRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var evt = await dbContext.StudyGroupEvents
            .Include(e => e.Attendees)
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

        if (evt is null) return NotFound();

        // Check if user is member of the group
        var isMember = await dbContext.StudyGroupMembers
            .AnyAsync(m => m.StudyGroupId == evt.StudyGroupId && m.UserId == studentId, cancellationToken);

        if (!isMember) return Forbid();

        var existing = evt.Attendees.FirstOrDefault(a => a.UserId == studentId);
        if (existing != null)
        {
            existing.IsAttending = request.IsAttending;
            existing.RespondedAtUtc = DateTimeOffset.UtcNow;
        }
        else
        {
            var attendee = new StudyGroupEventAttendee
            {
                StudyGroupEventId = eventId,
                UserId = studentId,
                IsAttending = request.IsAttending,
                RespondedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.StudyGroupEventAttendees.Add(attendee);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "RSVP updated." });
    }
}

public sealed record StudyGroupListResponse(
    Guid Id,
    string Name,
    string Description,
    string Subject,
    string CourseId,
    string Status,
    int MaxMembers,
    bool IsPrivate,
    Guid OwnerUserId,
    string OwnerName,
    int MemberCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record StudyGroupDetailResponse(
    Guid Id,
    string Name,
    string Description,
    string Subject,
    string CourseId,
    string Status,
    int MaxMembers,
    bool IsPrivate,
    Guid OwnerUserId,
    string OwnerName,
    IReadOnlyList<StudyGroupMemberResponse> Members,
    IReadOnlyList<StudyGroupPostResponse> Posts,
    IReadOnlyList<StudyGroupEventResponse> Events,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record StudyGroupMemberResponse(
    Guid Id,
    Guid UserId,
    string UserName,
    string Role,
    DateTimeOffset JoinedAtUtc);

public sealed record StudyGroupPostResponse(
    Guid Id,
    Guid AuthorUserId,
    string AuthorName,
    string Content,
    Guid? ParentPostId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record StudyGroupEventResponse(
    Guid Id,
    string Title,
    string Description,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    string Location,
    bool IsVirtual,
    string MeetingUrl,
    Guid CreatorUserId,
    IReadOnlyList<StudyGroupEventAttendeeResponse> Attendees);

public sealed record StudyGroupEventAttendeeResponse(
    Guid Id,
    Guid UserId,
    bool IsAttending,
    DateTimeOffset RespondedAtUtc);

public sealed record CreateStudyGroupRequest(
    string Name,
    string? Description,
    string? Subject,
    string? CourseId,
    int MaxMembers = 10,
    bool IsPrivate = false);

public sealed record UpdateStudyGroupRequest(
    string? Name,
    string? Description,
    string? Subject,
    string? CourseId,
    int? MaxMembers,
    bool? IsPrivate,
    string? Status);

public sealed record CreatePostRequest(
    string Content,
    Guid? ParentPostId);

public sealed record CreateEventRequest(
    string Title,
    string? Description,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    string? Location,
    bool IsVirtual,
    string? MeetingUrl);

public sealed record RsvpRequest(bool IsAttending);