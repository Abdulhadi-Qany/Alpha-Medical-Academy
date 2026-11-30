using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

public interface IBookmarkService
{
    Task<IReadOnlyCollection<LessonBookmark>> GetBookmarksAsync(Guid studentId, Guid? lessonId = null, BookmarkType? type = null, CancellationToken cancellationToken = default);

    Task<LessonBookmark?> AddAsync(Guid studentId, Guid lessonId, BookmarkType type, string? resourceId = null, double? videoPositionSeconds = null, string? note = null, CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(Guid studentId, Guid bookmarkId, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Guid studentId, Guid bookmarkId, string? note = null, double? videoPositionSeconds = null, CancellationToken cancellationToken = default);
}

public sealed class BookmarkService(ApplicationDbContext dbContext) : IBookmarkService
{
    public async Task<IReadOnlyCollection<LessonBookmark>> GetBookmarksAsync(Guid studentId, Guid? lessonId = null, BookmarkType? type = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.LessonBookmarks.AsNoTracking()
            .Where(b => b.StudentUserId == studentId);

        if (lessonId.HasValue) query = query.Where(b => b.LessonId == lessonId.Value);
        if (type.HasValue) query = query.Where(b => b.Type == type.Value);

        return await query.OrderByDescending(b => b.CreatedAtUtc).ToListAsync(cancellationToken);
    }

    public async Task<LessonBookmark?> AddAsync(Guid studentId, Guid lessonId, BookmarkType type, string? resourceId = null, double? videoPositionSeconds = null, string? note = null, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.LessonBookmarks
            .SingleOrDefaultAsync(b => b.StudentUserId == studentId && b.LessonId == lessonId && b.Type == type && b.ResourceId == resourceId, cancellationToken);
        if (existing is not null) return existing;

        var bookmark = new LessonBookmark
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            LessonId = lessonId,
            Type = type,
            ResourceId = resourceId,
            VideoPositionSeconds = videoPositionSeconds,
            Note = note,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.LessonBookmarks.Add(bookmark);
        await dbContext.SaveChangesAsync(cancellationToken);
        return bookmark;
    }

    public async Task<bool> RemoveAsync(Guid studentId, Guid bookmarkId, CancellationToken cancellationToken = default)
    {
        var bookmark = await dbContext.LessonBookmarks
            .SingleOrDefaultAsync(b => b.Id == bookmarkId && b.StudentUserId == studentId, cancellationToken);
        if (bookmark is null) return false;

        dbContext.LessonBookmarks.Remove(bookmark);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateAsync(Guid studentId, Guid bookmarkId, string? note = null, double? videoPositionSeconds = null, CancellationToken cancellationToken = default)
    {
        var bookmark = await dbContext.LessonBookmarks
            .SingleOrDefaultAsync(b => b.Id == bookmarkId && b.StudentUserId == studentId, cancellationToken);
        if (bookmark is null) return false;

        if (note is not null) bookmark.Note = note;
        if (videoPositionSeconds.HasValue) bookmark.VideoPositionSeconds = videoPositionSeconds;

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}