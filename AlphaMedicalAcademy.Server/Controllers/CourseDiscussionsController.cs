using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/courses/{courseId:guid}/discussions")]
[Authorize]
public sealed class CourseDiscussionsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPosts(Guid courseId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Page must be positive and pageSize must be between 1 and 50." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await GetCourseAsync(courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!await CanAccessCourseAsync(course, userId, cancellationToken)) return NotFound();
        var canModerate = CanModerate(course, userId);

        var query = dbContext.CourseDiscussionPosts.AsNoTracking().Where(post => post.CourseId == courseId);
        var totalCount = await query.CountAsync(cancellationToken);
        var posts = await query.OrderByDescending(post => post.IsPinned)
            .ThenByDescending(post => post.UpdatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(post => new DiscussionPostResponse(post.Id, post.Title, post.Body,
                post.Author.FirstName + " " + post.Author.LastName, post.CreatedAtUtc, post.UpdatedAtUtc,
                post.IsPinned, post.IsLocked, post.Replies.Count(), post.AuthorUserId == userId || canModerate, canModerate))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new DiscussionPageResponse(posts, page, pageSize, totalCount));
    }

    [HttpPost]
    public async Task<IActionResult> CreatePost(Guid courseId, CreatePostRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await GetCourseAsync(courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!await CanAccessCourseAsync(course, userId, cancellationToken)) return NotFound();

        var now = DateTimeOffset.UtcNow;
        var post = new CourseDiscussionPost
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            AuthorUserId = userId,
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.CourseDiscussionPosts.Add(post);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetPost), new { courseId, postId = post.Id },
            new DiscussionPostResponse(post.Id, post.Title, post.Body, CurrentDisplayName(), post.CreatedAtUtc,
                post.UpdatedAtUtc, false, false, 0, true, CanModerate(course, userId)));
    }

    [HttpGet("{postId:guid}")]
    public async Task<IActionResult> GetPost(Guid courseId, Guid postId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await GetCourseAsync(courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!await CanAccessCourseAsync(course, userId, cancellationToken)) return NotFound();
        var canModerate = CanModerate(course, userId);

        var post = await dbContext.CourseDiscussionPosts.AsNoTracking()
            .Where(item => item.Id == postId && item.CourseId == courseId)
            .Select(item => new DiscussionPostResponse(item.Id, item.Title, item.Body,
                item.Author.FirstName + " " + item.Author.LastName, item.CreatedAtUtc, item.UpdatedAtUtc,
                item.IsPinned, item.IsLocked, item.Replies.Count(), item.AuthorUserId == userId || canModerate, canModerate))
            .SingleOrDefaultAsync(cancellationToken);
        if (post is null) return NotFound();

        var replies = await dbContext.CourseDiscussionReplies.AsNoTracking()
            .Where(reply => reply.PostId == postId)
            .OrderBy(reply => reply.CreatedAtUtc)
            .Take(200)
            .Select(reply => new DiscussionReplyResponse(reply.Id, reply.Body,
                reply.Author.FirstName + " " + reply.Author.LastName, reply.CreatedAtUtc,
                reply.UpdatedAtUtc, reply.AuthorUserId == userId || canModerate, canModerate))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new DiscussionThreadResponse(post, replies, post.ReplyCount > replies.Count));
    }

    [HttpPut("{postId:guid}")]
    public async Task<IActionResult> UpdatePost(Guid courseId, Guid postId, CreatePostRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var post = await dbContext.CourseDiscussionPosts.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == postId && item.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();
        if (!await CanAccessCourseAsync(post.Course, userId, cancellationToken)) return NotFound();
        var canModerate = CanModerate(post.Course, userId);
        if (post.AuthorUserId != userId && !canModerate) return Forbid();
        if (post.IsLocked && !canModerate) return ThreadLocked();

        post.Title = request.Title.Trim();
        post.Body = request.Body.Trim();
        post.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(await GetPostResponseAsync(post, userId, cancellationToken));
    }

    [HttpDelete("{postId:guid}")]
    public async Task<IActionResult> DeletePost(Guid courseId, Guid postId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var post = await dbContext.CourseDiscussionPosts.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == postId && item.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();
        if (!await CanAccessCourseAsync(post.Course, userId, cancellationToken)) return NotFound();
        var canModerate = CanModerate(post.Course, userId);
        if (post.AuthorUserId != userId && !canModerate) return Forbid();
        if (post.IsLocked && !canModerate) return ThreadLocked();
        dbContext.CourseDiscussionPosts.Remove(post);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{postId:guid}/replies")]
    public async Task<IActionResult> CreateReply(Guid courseId, Guid postId, ReplyRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var post = await dbContext.CourseDiscussionPosts.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == postId && item.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();
        if (!await CanAccessCourseAsync(post.Course, userId, cancellationToken)) return NotFound();
        if (post.IsLocked) return ThreadLocked();

        var now = DateTimeOffset.UtcNow;
        var reply = new CourseDiscussionReply
        {
            Id = Guid.NewGuid(),
            PostId = postId,
            AuthorUserId = userId,
            Body = request.Body.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        post.UpdatedAtUtc = now;
        dbContext.CourseDiscussionReplies.Add(reply);
        if (post.AuthorUserId != userId)
        {
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(), RecipientUserId = post.AuthorUserId, Type = "DiscussionReply",
                Title = "New reply to your discussion", Message = $"Someone replied to “{post.Title}” in {post.Course.Title}.",
                Link = $"/student/courses/{courseId}/discussions?postId={postId}", CreatedAtUtc = now
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetPost), new { courseId, postId },
            new DiscussionReplyResponse(reply.Id, reply.Body, CurrentDisplayName(), reply.CreatedAtUtc,
                reply.UpdatedAtUtc, true, CanModerate(post.Course, userId)));
    }

    [HttpPut("{postId:guid}/replies/{replyId:guid}")]
    public async Task<IActionResult> UpdateReply(Guid courseId, Guid postId, Guid replyId, ReplyRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var reply = await dbContext.CourseDiscussionReplies
            .Include(item => item.Post).ThenInclude(post => post.Course)
            .SingleOrDefaultAsync(item => item.Id == replyId && item.PostId == postId && item.Post.CourseId == courseId, cancellationToken);
        if (reply is null) return NotFound();
        if (!await CanAccessCourseAsync(reply.Post.Course, userId, cancellationToken)) return NotFound();
        var canModerate = CanModerate(reply.Post.Course, userId);
        if (reply.AuthorUserId != userId && !canModerate) return Forbid();
        if (reply.Post.IsLocked && !canModerate) return ThreadLocked();

        reply.Body = request.Body.Trim();
        reply.UpdatedAtUtc = DateTimeOffset.UtcNow;
        reply.Post.UpdatedAtUtc = reply.UpdatedAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);
        var authorName = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == reply.AuthorUserId)
            .Select(user => user.FirstName + " " + user.LastName)
            .SingleAsync(cancellationToken);
        return Ok(new DiscussionReplyResponse(reply.Id, reply.Body, authorName,
            reply.CreatedAtUtc, reply.UpdatedAtUtc, true, canModerate));
    }

    [HttpDelete("{postId:guid}/replies/{replyId:guid}")]
    public async Task<IActionResult> DeleteReply(Guid courseId, Guid postId, Guid replyId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var reply = await dbContext.CourseDiscussionReplies
            .Include(item => item.Post).ThenInclude(post => post.Course)
            .SingleOrDefaultAsync(item => item.Id == replyId && item.PostId == postId && item.Post.CourseId == courseId, cancellationToken);
        if (reply is null) return NotFound();
        if (!await CanAccessCourseAsync(reply.Post.Course, userId, cancellationToken)) return NotFound();
        var canModerate = CanModerate(reply.Post.Course, userId);
        if (reply.AuthorUserId != userId && !canModerate) return Forbid();
        if (reply.Post.IsLocked && !canModerate) return ThreadLocked();

        dbContext.CourseDiscussionReplies.Remove(reply);
        reply.Post.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{postId:guid}/moderation")]
    public async Task<IActionResult> ModeratePost(Guid courseId, Guid postId, ModerationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var post = await dbContext.CourseDiscussionPosts.Include(item => item.Course)
            .SingleOrDefaultAsync(item => item.Id == postId && item.CourseId == courseId, cancellationToken);
        if (post is null) return NotFound();
        if (!CanModerate(post.Course, userId)) return Forbid();

        post.IsPinned = request.IsPinned;
        post.IsLocked = request.IsLocked;
        post.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(await GetPostResponseAsync(post, userId, cancellationToken));
    }

    private async Task<DiscussionPostResponse> GetPostResponseAsync(CourseDiscussionPost post, Guid userId,
        CancellationToken cancellationToken)
    {
        var authorName = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == post.AuthorUserId)
            .Select(user => user.FirstName + " " + user.LastName)
            .SingleAsync(cancellationToken);
        var replyCount = await dbContext.CourseDiscussionReplies.CountAsync(reply => reply.PostId == post.Id, cancellationToken);
        var canModerate = CanModerate(post.Course, userId);
        return new DiscussionPostResponse(post.Id, post.Title, post.Body, authorName, post.CreatedAtUtc,
            post.UpdatedAtUtc, post.IsPinned, post.IsLocked, replyCount,
            post.AuthorUserId == userId || canModerate, canModerate);
    }

    private Task<Course?> GetCourseAsync(Guid courseId, CancellationToken cancellationToken) =>
        dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(course => course.Id == courseId, cancellationToken);

    private async Task<bool> CanAccessCourseAsync(Course course, Guid userId, CancellationToken cancellationToken) =>
        CanModerate(course, userId)
        || (course.Status == CourseStatus.Published && await dbContext.Enrollments.AsNoTracking()
            .AnyAsync(enrollment => enrollment.CourseId == course.Id && enrollment.StudentUserId == userId
                && (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Completed)
                && (enrollment.ExpiresAtUtc == null || enrollment.ExpiresAtUtc > DateTimeOffset.UtcNow), cancellationToken));

    private bool CanModerate(Course course, Guid userId) =>
        User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)
        || course.InstructorUserId == userId;

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private string CurrentDisplayName() =>
        $"{User.FindFirstValue("given_name") ?? string.Empty} {User.FindFirstValue("family_name") ?? string.Empty}".Trim();

    private ConflictObjectResult ThreadLocked() => Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "This discussion is locked and no longer accepts changes or replies."
    });

    public sealed record CreatePostRequest(
        [Required, StringLength(180, MinimumLength = 5)] string Title,
        [Required, StringLength(10000, MinimumLength = 10)] string Body);

    public sealed record ReplyRequest([Required, StringLength(10000, MinimumLength = 2)] string Body);

    public sealed record ModerationRequest(bool IsLocked, bool IsPinned);

    public sealed record DiscussionPostResponse(Guid Id, string Title, string Body, string AuthorName,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, bool IsPinned, bool IsLocked,
        int ReplyCount, bool CanEdit, bool CanModerate);

    public sealed record DiscussionReplyResponse(Guid Id, string Body, string AuthorName,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, bool CanEdit, bool CanModerate);

    public sealed record DiscussionThreadResponse(DiscussionPostResponse Post,
        IReadOnlyCollection<DiscussionReplyResponse> Replies, bool HasMoreReplies);

    public sealed record DiscussionPageResponse(IReadOnlyCollection<DiscussionPostResponse> Items,
        int Page, int PageSize, int TotalCount);
}
