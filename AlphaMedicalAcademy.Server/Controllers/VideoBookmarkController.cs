using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/lessons/{lessonId:guid}/bookmarks")]
[Authorize]
public sealed class VideoBookmarkController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetBookmarks(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId)
        {
            var enrollment = await dbContext.Enrollments.AsNoTracking()
                .FirstOrDefaultAsync(e => e.StudentUserId == userId && e.CourseId == lesson.Section.CourseId, cancellationToken);
            if (enrollment is null) return Forbid();
        }

        var bookmarks = await dbContext.VideoBookmarks.AsNoTracking()
            .Where(b => b.StudentUserId == userId && b.LessonId == lessonId)
            .OrderByDescending(b => b.PositionSeconds)
            .Select(b => new BookmarkResponse(b.Id, b.PositionSeconds, b.Label, b.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(bookmarks);
    }

    [HttpPost]
    public async Task<IActionResult> AddBookmark(Guid lessonId, AddBookmarkRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId)
        {
            var enrollment = await dbContext.Enrollments.AsNoTracking()
                .FirstOrDefaultAsync(e => e.StudentUserId == userId && e.CourseId == lesson.Section.CourseId, cancellationToken);
            if (enrollment is null) return Forbid();
        }

        if (request.PositionSeconds < 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Position must be non-negative." });

        var bookmark = new VideoBookmark
        {
            Id = Guid.NewGuid(),
            StudentUserId = userId,
            LessonId = lessonId,
            PositionSeconds = request.PositionSeconds,
            Label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.VideoBookmarks.Add(bookmark);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetBookmark), new { lessonId, bookmarkId = bookmark.Id },
            new BookmarkResponse(bookmark.Id, bookmark.PositionSeconds, bookmark.Label, bookmark.CreatedAtUtc));
    }

    [HttpGet("{bookmarkId:guid}")]
    public async Task<IActionResult> GetBookmark(Guid lessonId, Guid bookmarkId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var bookmark = await dbContext.VideoBookmarks.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == bookmarkId && b.LessonId == lessonId && b.StudentUserId == userId, cancellationToken);
        if (bookmark is null) return NotFound(new ProblemDetails { Status = 404, Title = "Bookmark not found" });

        return Ok(new BookmarkResponse(bookmark.Id, bookmark.PositionSeconds, bookmark.Label, bookmark.CreatedAtUtc));
    }

    [HttpPut("{bookmarkId:guid}")]
    public async Task<IActionResult> UpdateBookmark(Guid lessonId, Guid bookmarkId, UpdateBookmarkRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var bookmark = await dbContext.VideoBookmarks
            .FirstOrDefaultAsync(b => b.Id == bookmarkId && b.LessonId == lessonId && b.StudentUserId == userId, cancellationToken);
        if (bookmark is null) return NotFound(new ProblemDetails { Status = 404, Title = "Bookmark not found" });

        if (request.PositionSeconds.HasValue)
        {
            if (request.PositionSeconds.Value < 0)
                return BadRequest(new ProblemDetails { Status = 400, Title = "Position must be non-negative." });
            bookmark.PositionSeconds = request.PositionSeconds.Value;
        }
        if (request.Label != null) bookmark.Label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new BookmarkResponse(bookmark.Id, bookmark.PositionSeconds, bookmark.Label, bookmark.CreatedAtUtc));
    }

    [HttpDelete("{bookmarkId:guid}")]
    public async Task<IActionResult> DeleteBookmark(Guid lessonId, Guid bookmarkId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var bookmark = await dbContext.VideoBookmarks
            .FirstOrDefaultAsync(b => b.Id == bookmarkId && b.LessonId == lessonId && b.StudentUserId == userId, cancellationToken);
        if (bookmark is null) return NotFound(new ProblemDetails { Status = 404, Title = "Bookmark not found" });

        dbContext.VideoBookmarks.Remove(bookmark);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    public sealed record BookmarkResponse(Guid Id, int PositionSeconds, string? Label, DateTimeOffset CreatedAtUtc);
    public sealed record AddBookmarkRequest(int PositionSeconds, [StringLength(200)] string? Label);
    public sealed record UpdateBookmarkRequest(int? PositionSeconds, [StringLength(200)] string? Label);
}