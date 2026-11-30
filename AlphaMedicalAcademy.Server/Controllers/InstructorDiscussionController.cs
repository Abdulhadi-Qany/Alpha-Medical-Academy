using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/discussions")]
[Authorize]
public sealed class InstructorDiscussionController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid courseId,
        [FromQuery] string? search,
        [FromQuery] bool? isPinned,
        [FromQuery] string? sort = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var query = dbContext.CourseDiscussionPosts.AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Replies)
            .Where(p => p.CourseId == courseId)
            .AsQueryable();

        if (isPinned.HasValue) query = query.Where(p => p.IsPinned == isPinned.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Title.Contains(term) || p.Body.Contains(term));
        }

        query = sort switch
        {
            "title" => query.OrderBy(p => p.Title),
            "oldest" => query.OrderBy(p => p.CreatedAtUtc),
            "latest_reply" => query.OrderByDescending(p => p.UpdatedAtUtc),
            _ => query.OrderByDescending(p => p.IsPinned).ThenByDescending(p => p.UpdatedAtUtc),
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => MapPost(p))
            .ToListAsync(cancellationToken);

        return Ok(new InstructorDiscussionPage(items, page, pageSize, totalCount));
    }

    [HttpGet("{postId:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid postId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var post = await dbContext.CourseDiscussionPosts.AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Replies).ThenInclude(r => r.Author)
            .SingleOrDefaultAsync(p => p.Id == postId && p.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();

        var course = await dbContext.Courses.AsNoTracking().Select(c => c.InstructorUserId).SingleAsync(cancellationToken);
        var replies = post.Replies.OrderBy(r => r.CreatedAtUtc)
            .Select(r => new InstructorDiscussionReply(
                r.Id, r.Body, r.AuthorUserId,
                r.Author.FirstName + " " + r.Author.LastName, r.Author.Email,
                r.AuthorUserId == course, r.CreatedAtUtc, r.UpdatedAtUtc))
            .ToList();

        return Ok(new InstructorDiscussionDetail(
            post.Id, post.Title, post.Body, null, null,
            post.AuthorUserId, post.Author.FirstName + " " + post.Author.LastName, post.Author.Email,
            post.IsPinned, false, replies.Count, post.CreatedAtUtc, post.UpdatedAtUtc,
            post.Replies.Count > 0 ? (DateTimeOffset?)post.Replies.Max(r => r.CreatedAtUtc) : null,
            replies));
    }

    [HttpPost("{postId:guid}/reply")]
    public async Task<IActionResult> Reply(Guid courseId, Guid postId, [FromBody] InstructorReplyRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Reply content is required." });

        var post = await dbContext.CourseDiscussionPosts
            .SingleOrDefaultAsync(p => p.Id == postId && p.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();

        var now = DateTimeOffset.UtcNow;
        var reply = new CourseDiscussionReply
        {
            Id = Guid.NewGuid(),
            PostId = postId,
            AuthorUserId = userId.Value,
            Body = request.Content.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        post.UpdatedAtUtc = now;
        dbContext.CourseDiscussionReplies.Add(reply);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { reply.Id });
    }

    [HttpPut("{postId:guid}/pin")]
    public async Task<IActionResult> Pin(Guid courseId, Guid postId, [FromBody] InstructorPinRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var post = await dbContext.CourseDiscussionPosts.SingleOrDefaultAsync(p => p.Id == postId && p.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();
        post.IsPinned = request.Pinned;
        post.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{postId:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid courseId, Guid postId, [FromBody] InstructorResolveRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var post = await dbContext.CourseDiscussionPosts.SingleOrDefaultAsync(p => p.Id == postId && p.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();
        post.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{postId:guid}")]
    public async Task<IActionResult> Delete(Guid courseId, Guid postId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var post = await dbContext.CourseDiscussionPosts.SingleOrDefaultAsync(p => p.Id == postId && p.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();
        dbContext.CourseDiscussionPosts.Remove(post);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static InstructorDiscussionPost MapPost(CourseDiscussionPost p) => new(
        p.Id, p.Title, p.Body, null, null,
        p.AuthorUserId, p.Author.FirstName + " " + p.Author.LastName, p.Author.Email,
        p.IsPinned, false, p.Replies.Count, p.CreatedAtUtc, p.UpdatedAtUtc,
        p.Replies.Count > 0 ? (DateTimeOffset?)p.Replies.Max(r => r.CreatedAtUtc) : null);

    private async Task<bool> CanManageCourseAsync(Guid courseId, Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return false;
        return await dbContext.InstructorCourseAssignments.AnyAsync(
            a => a.InstructorProfileId == profile.Id && a.CourseId == courseId, cancellationToken);
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}

public sealed record InstructorReplyRequest(string Content);
public sealed record InstructorPinRequest(bool Pinned);
public sealed record InstructorResolveRequest(bool Resolved);

public sealed record InstructorDiscussionReply(
    Guid Id,
    string Content,
    Guid StudentUserId,
    string StudentName,
    string StudentEmail,
    bool IsInstructorReply,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record InstructorDiscussionPost(
    Guid Id,
    string Title,
    string Content,
    Guid? SectionId,
    Guid? LessonId,
    Guid StudentUserId,
    string StudentName,
    string StudentEmail,
    bool IsPinned,
    bool IsResolved,
    int ReplyCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? LastReplyAtUtc);

public sealed record InstructorDiscussionDetail(
    Guid Id,
    string Title,
    string Content,
    Guid? SectionId,
    Guid? LessonId,
    Guid StudentUserId,
    string StudentName,
    string StudentEmail,
    bool IsPinned,
    bool IsResolved,
    int ReplyCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? LastReplyAtUtc,
    IReadOnlyCollection<InstructorDiscussionReply> Replies);

public sealed record InstructorDiscussionPage(
    IReadOnlyCollection<InstructorDiscussionPost> Items,
    int Page,
    int PageSize,
    int TotalCount);