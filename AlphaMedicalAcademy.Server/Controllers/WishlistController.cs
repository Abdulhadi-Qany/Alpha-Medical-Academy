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
    public async Task<IActionResult> GetMine(
        [FromQuery] string? search,
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? difficulty,
        [FromQuery] string? language,
        [FromQuery] string? availability,
        [FromQuery] string? enrollmentStatus,
        [FromQuery] bool? freeOnly,
        [FromQuery] bool? certificateAvailable,
        [FromQuery] int? minDurationMinutes,
        [FromQuery] int? maxDurationMinutes,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var query = dbContext.CourseWishlistItems.AsNoTracking()
            .Where(item => item.StudentUserId == studentId && item.Course.Status == CourseStatus.Published);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(item =>
                item.Course.Title.Contains(search) ||
                item.Course.ShortDescription.Contains(search));
        }
        if (departmentId.HasValue)
            query = query.Where(item => item.Course.DepartmentId == departmentId.Value);
        if (categoryId.HasValue)
            query = query.Where(item => item.Course.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(difficulty) &&
            Enum.TryParse<CourseDifficulty>(difficulty, true, out var parsedDifficulty))
            query = query.Where(item => item.Course.Difficulty == parsedDifficulty);
        if (!string.IsNullOrWhiteSpace(language))
            query = query.Where(item => item.Course.Language == language);
        if (freeOnly == true)
            query = query.Where(item => item.Course.Price == 0 && (item.Course.DiscountPrice == null || item.Course.DiscountPrice == 0));
        if (certificateAvailable == true)
            query = query.Where(item => item.Course.CertificateAvailable);
        if (minDurationMinutes.HasValue)
            query = query.Where(item => item.Course.DurationMinutes >= minDurationMinutes.Value);
        if (maxDurationMinutes.HasValue)
            query = query.Where(item => item.Course.DurationMinutes <= maxDurationMinutes.Value);
        if (minPrice.HasValue)
            query = query.Where(item => (item.Course.DiscountPrice ?? item.Course.Price) >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(item => (item.Course.DiscountPrice ?? item.Course.Price) <= maxPrice.Value);

        var now = DateTimeOffset.UtcNow;
        if (availability == "available")
            query = query.Where(item =>
                (!item.Course.EnrollmentStartUtc.HasValue || item.Course.EnrollmentStartUtc <= now) &&
                (!item.Course.EnrollmentEndUtc.HasValue || item.Course.EnrollmentEndUtc >= now));
        else if (availability == "coming-soon")
            query = query.Where(item => item.Course.EnrollmentStartUtc.HasValue && item.Course.EnrollmentStartUtc > now);
        else if (availability == "enrollment-closed")
            query = query.Where(item => item.Course.EnrollmentEndUtc.HasValue && item.Course.EnrollmentEndUtc < now);

        if (enrollmentStatus == "not-enrolled")
        {
            query = query.Where(item =>
                !dbContext.Enrollments.Any(e => e.StudentUserId == studentId && e.CourseId == item.CourseId));
        }
        else if (enrollmentStatus == "completed")
        {
            query = query.Where(item =>
                dbContext.Enrollments.Any(e =>
                    e.StudentUserId == studentId &&
                    e.CourseId == item.CourseId &&
                    e.Status == EnrollmentStatus.Completed));
        }
        else if (enrollmentStatus == "enrolled")
        {
            query = query.Where(item =>
                dbContext.Enrollments.Any(e =>
                    e.StudentUserId == studentId &&
                    e.CourseId == item.CourseId &&
                    (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.NotStarted)));
        }

        var items = await query
            .OrderByDescending(item => item.SavedAtUtc)
            .Select(item => new WishlistResponse(item.CourseId, item.SavedAtUtc,
                new CourseSummaryResponse(item.Course.Id, item.Course.Title, item.Course.Slug,
                    item.Course.ShortDescription, item.Course.ThumbnailUrl, item.Course.DepartmentId,
                    item.Course.Department.Name, item.Course.Department.Slug, item.Course.Category.Name,
                    item.Course.Difficulty.ToString(), item.Course.Language, item.Course.DurationMinutes,
                    item.Course.Price, item.Course.DiscountPrice, item.Course.CertificateAvailable,
                    item.Course.Instructor == null ? null : item.Course.Instructor.FirstName + " " + item.Course.Instructor.LastName),
                dbContext.Enrollments
                    .Where(e => e.StudentUserId == studentId && e.CourseId == item.CourseId)
                    .Select(e => (EnrollmentStatus?)e.Status)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(items);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var wishlist = dbContext.CourseWishlistItems.AsNoTracking()
            .Where(item => item.StudentUserId == studentId && item.Course.Status == CourseStatus.Published);
        var now = DateTimeOffset.UtcNow;

        var totalSaved = await wishlist.CountAsync(cancellationToken);
        var alreadyEnrolled = await wishlist.CountAsync(item =>
            dbContext.Enrollments.Any(e =>
                e.StudentUserId == studentId &&
                e.CourseId == item.CourseId &&
                (e.Status == EnrollmentStatus.Active ||
                 e.Status == EnrollmentStatus.Completed ||
                 e.Status == EnrollmentStatus.NotStarted)),
            cancellationToken);
        var upcomingCourses = await wishlist.CountAsync(item =>
            item.Course.EnrollmentStartUtc.HasValue && item.Course.EnrollmentStartUtc > now,
            cancellationToken);
        var totalLearningHours = await wishlist.SumAsync(item => item.Course.LearningHours, cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new WishlistSummaryResponse(
            totalSaved,
            totalSaved - alreadyEnrolled,
            alreadyEnrolled,
            upcomingCourses,
            totalLearningHours));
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

    public sealed record WishlistResponse(Guid CourseId, DateTimeOffset SavedAtUtc,
        CourseSummaryResponse Course, EnrollmentStatus? EnrollmentStatus);

    public sealed record WishlistSummaryResponse(int TotalSaved, int AvailableForEnrollment,
        int AlreadyEnrolled, int UpcomingCourses, decimal TotalLearningHours);

    public sealed record CourseSummaryResponse(Guid Id, string Title, string Slug, string ShortDescription,
        string? ThumbnailUrl, Guid DepartmentId, string Department, string DepartmentSlug, string Category,
        string Difficulty, string Language, int DurationMinutes, decimal Price, decimal? DiscountPrice,
        bool CertificateAvailable, string? InstructorName);
}
