using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/bookmarks")]
[Authorize]
public sealed class BookmarksController(ApplicationDbContext dbContext, IBookmarkService bookmarkService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetBookmarks(
        [FromQuery] Guid? lessonId,
        [FromQuery] string? type,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var bookmarkType = Enum.TryParse<BookmarkType>(type, true, out var bt) ? bt : (BookmarkType?)null;
        var bookmarks = await dbContext.LessonBookmarks.AsNoTracking()
            .Where(b => b.StudentUserId == studentId && (!lessonId.HasValue || b.LessonId == lessonId.Value))
            .Include(b => b.Lesson)
                .ThenInclude(l => l.Section)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(bookmarks.Select(MapToResponse));
    }

    [HttpPost]
    public async Task<IActionResult> AddBookmark(
        [FromBody] AddBookmarkRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        if (!await dbContext.CourseLessons.AsNoTracking().AnyAsync(l => l.Id == request.LessonId && l.Section.Course.Status == CourseStatus.Published, cancellationToken))
            return NotFound();

        var existing = await dbContext.LessonBookmarks.SingleOrDefaultAsync(
            b => b.StudentUserId == studentId && b.LessonId == request.LessonId && b.Type == request.Type && b.ResourceId == request.ResourceId, cancellationToken);
        if (existing is not null) return Ok(MapToResponse(existing));

        var newBookmark = new LessonBookmark
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            LessonId = request.LessonId,
            Type = request.Type,
            ResourceId = request.ResourceId,
            VideoPositionSeconds = request.VideoPositionSeconds,
            Note = request.Note,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.LessonBookmarks.Add(newBookmark);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetBookmarks), new { id = newBookmark.Id }, MapToResponse(newBookmark));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> RemoveBookmark(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var bookmark = await dbContext.LessonBookmarks
            .SingleOrDefaultAsync(b => b.Id == id && b.StudentUserId == studentId, cancellationToken);
        if (bookmark is null) return NotFound();

        dbContext.LessonBookmarks.Remove(bookmark);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> UpdateBookmark(Guid id, [FromBody] UpdateBookmarkRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var bookmark = await dbContext.LessonBookmarks
            .SingleOrDefaultAsync(b => b.Id == id && b.StudentUserId == studentId, cancellationToken);
        if (bookmark is null) return NotFound();

        if (request.Note is not null) bookmark.Note = request.Note;
        if (request.VideoPositionSeconds.HasValue) bookmark.VideoPositionSeconds = request.VideoPositionSeconds;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(MapToResponse(bookmark));
    }

    private static BookmarkResponse MapToResponse(LessonBookmark bookmark) => new(
        bookmark.Id,
        bookmark.LessonId,
        bookmark.Lesson?.Title,
        bookmark.Type,
        bookmark.ResourceId,
        bookmark.VideoPositionSeconds,
        bookmark.Note,
        bookmark.CreatedAtUtc);

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}

public sealed record AddBookmarkRequest(
    Guid LessonId,
    BookmarkType Type,
    string? ResourceId = null,
    double? VideoPositionSeconds = null,
    string? Note = null);

public sealed record UpdateBookmarkRequest(
    string? Note = null,
    double? VideoPositionSeconds = null);

public sealed record BookmarkResponse(
    Guid Id,
    Guid LessonId,
    string? LessonTitle,
    BookmarkType Type,
    string? ResourceId,
    double? VideoPositionSeconds,
    string? Note,
    DateTimeOffset CreatedAtUtc);