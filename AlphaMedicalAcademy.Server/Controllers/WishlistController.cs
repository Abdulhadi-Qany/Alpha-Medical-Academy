using System.Data;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/wishlist")]
[Authorize]
public sealed class WishlistController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var items = await dbContext.CourseWishlistItems.AsNoTracking()
            .Where(item => item.StudentUserId == studentId && item.Course.Status == CourseStatus.Published)
            .OrderByDescending(item => item.SavedAtUtc)
            .Select(item => new WishlistResponse(item.CourseId, item.SavedAtUtc,
                new CourseSummaryResponse(item.Course.Id, item.Course.Title, item.Course.Slug,
                    item.Course.ShortDescription, item.Course.ThumbnailUrl, item.Course.DepartmentId,
                    item.Course.Department.Name, item.Course.Department.Slug, item.Course.Category.Name,
                    item.Course.Difficulty.ToString(), item.Course.Language, item.Course.DurationMinutes,
                    item.Course.Price, item.Course.DiscountPrice, item.Course.CertificateAvailable,
                    item.Course.Instructor == null ? null : item.Course.Instructor.FirstName + " " + item.Course.Instructor.LastName)))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(items);
    }

    [HttpPost("courses/{courseId:guid}")]
    public async Task<IActionResult> SaveCourse(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var isPublished = await dbContext.Courses.AsNoTracking()
            .AnyAsync(course => course.Id == courseId && course.Status == CourseStatus.Published, cancellationToken);
        if (!isPublished) return NotFound();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existing = await dbContext.CourseWishlistItems.AsNoTracking()
            .SingleOrDefaultAsync(item => item.StudentUserId == studentId && item.CourseId == courseId, cancellationToken);
        if (existing is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }

        dbContext.CourseWishlistItems.Add(new CourseWishlistItem
        {
            Id = Guid.NewGuid(), StudentUserId = studentId, CourseId = courseId,
            SavedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("courses/{courseId:guid}")]
    public async Task<IActionResult> RemoveCourse(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var item = await dbContext.CourseWishlistItems.SingleOrDefaultAsync(
            wishlistItem => wishlistItem.StudentUserId == studentId && wishlistItem.CourseId == courseId,
            cancellationToken);
        if (item is null) return NoContent();
        dbContext.CourseWishlistItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    public sealed record WishlistResponse(Guid CourseId, DateTimeOffset SavedAtUtc, CourseSummaryResponse Course);

    public sealed record CourseSummaryResponse(Guid Id, string Title, string Slug, string ShortDescription,
        string? ThumbnailUrl, Guid DepartmentId, string Department, string DepartmentSlug, string Category,
        string Difficulty, string Language, int DurationMinutes, decimal Price, decimal? DiscountPrice,
        bool CertificateAvailable, string? InstructorName);
}
