using System.ComponentModel.DataAnnotations;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class CatalogController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken)
    {
        var departments = await dbContext.Departments
            .AsNoTracking()
            .Where(department => department.IsActive)
            .OrderBy(department => department.Name)
            .Select(department => new DepartmentResponse(
                department.Id,
                department.Name,
                department.Slug,
                department.Description,
                department.Courses.Count(course => course.Status == CourseStatus.Published)))
            .ToListAsync(cancellationToken);

        return Ok(departments);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await dbContext.CourseCategories
            .AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => new CategoryResponse(
                category.Id,
                category.Name,
                category.Slug,
                category.Description,
                category.Courses.Count(course => course.Status == CourseStatus.Published)))
            .ToListAsync(cancellationToken);

        return Ok(categories);
    }

    [HttpGet("courses")]
    public async Task<IActionResult> GetCourses(
        [FromQuery] string? search,
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? categoryId,
        [FromQuery] CourseDifficulty? difficulty,
        [FromQuery] string? language,
        [FromQuery] decimal? minimumPrice,
        [FromQuery] decimal? maximumPrice,
        [FromQuery] string? sort = "newest",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Page must be positive, page offsets must fit within supported limits, and pageSize must be between 1 and 100."
            });
        }
        if (minimumPrice is < 0 || maximumPrice is < 0
            || (minimumPrice.HasValue && maximumPrice.HasValue && minimumPrice > maximumPrice))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Price filters must be non-negative and minimumPrice cannot exceed maximumPrice."
            });
        }
        if (!string.IsNullOrWhiteSpace(sort) && sort is not ("newest" or "popular" or "title" or "price-low" or "price-high"))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Sort must be newest, popular, title, price-low, or price-high."
            });
        }

        var query = dbContext.Courses.AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (term.Length > 120)
            {
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Search text cannot exceed 120 characters." });
            }
            query = query.Where(course => course.Title.Contains(term)
                || course.ShortDescription.Contains(term)
                || course.FullDescription.Contains(term));
        }
        if (departmentId.HasValue) query = query.Where(course => course.DepartmentId == departmentId.Value);
        if (categoryId.HasValue) query = query.Where(course => course.CategoryId == categoryId.Value);
        if (difficulty.HasValue) query = query.Where(course => course.Difficulty == difficulty.Value);
        if (!string.IsNullOrWhiteSpace(language)) query = query.Where(course => course.Language == language.Trim());
        if (minimumPrice.HasValue) query = query.Where(course => (course.DiscountPrice ?? course.Price) >= minimumPrice.Value);
        if (maximumPrice.HasValue) query = query.Where(course => (course.DiscountPrice ?? course.Price) <= maximumPrice.Value);

        query = sort switch
        {
            "title" => query.OrderBy(course => course.Title),
            "price-low" => query.OrderBy(course => course.DiscountPrice ?? course.Price).ThenBy(course => course.Title),
            "price-high" => query.OrderByDescending(course => course.DiscountPrice ?? course.Price).ThenBy(course => course.Title),
            "popular" => query.OrderByDescending(course => dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id))
                .ThenByDescending(course => course.CreatedAtUtc),
            _ => query.OrderByDescending(course => course.CreatedAtUtc).ThenBy(course => course.Id)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var courses = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(course => new CourseSummaryResponse(
                course.Id,
                course.Title,
                course.Slug,
                course.ShortDescription,
                course.ThumbnailUrl,
                course.DepartmentId,
                course.Department.Name,
                course.Department.Slug,
                course.Category.Name,
                course.Difficulty.ToString(),
                course.Language,
                course.DurationMinutes,
                course.Price,
                course.DiscountPrice,
                course.CertificateAvailable,
                course.Instructor == null ? null : course.Instructor.FirstName + " " + course.Instructor.LastName,
                dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id)))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<CourseSummaryResponse>(courses, page, pageSize, totalCount));
    }

    [HttpGet("courses/{slug}")]
    public async Task<IActionResult> GetCourse(string slug, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking()
            .Where(candidate => candidate.Status == CourseStatus.Published && candidate.Slug == slug)
            .Select(candidate => new CourseDetailResponse(
                candidate.Id,
                candidate.Title,
                candidate.Slug,
                candidate.ShortDescription,
                candidate.FullDescription,
                candidate.ThumbnailUrl,
                candidate.PromotionalVideoUrl,
                candidate.DepartmentId,
                candidate.Department.Name,
                candidate.Department.Slug,
                candidate.Category.Name,
                candidate.Difficulty.ToString(),
                candidate.Language,
                candidate.DurationMinutes,
                candidate.Price,
                candidate.DiscountPrice,
                candidate.CertificateAvailable,
                candidate.Instructor == null ? null : candidate.Instructor.FirstName + " " + candidate.Instructor.LastName,
                candidate.LearningObjectives.OrderBy(objective => objective.Position).Select(objective => objective.Description).ToArray()))
            .SingleOrDefaultAsync(cancellationToken);

        return course is null ? NotFound() : Ok(course);
    }

    public sealed record DepartmentResponse(Guid Id, string Name, string Slug, string Description, int PublishedCourseCount);

    public sealed record CategoryResponse(Guid Id, string Name, string Slug, string Description, int PublishedCourseCount);

    public sealed record CourseSummaryResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string? ThumbnailUrl,
        Guid DepartmentId, string Department, string DepartmentSlug, string Category, string Difficulty, string Language,
        int DurationMinutes, decimal Price, decimal? DiscountPrice, bool CertificateAvailable, string? InstructorName,
        int EnrollmentCount);

    public sealed record CourseDetailResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string FullDescription,
        string? ThumbnailUrl, string? PromotionalVideoUrl, Guid DepartmentId, string Department, string DepartmentSlug,
        string Category, string Difficulty, string Language, int DurationMinutes, decimal Price,
        decimal? DiscountPrice, bool CertificateAvailable, string? InstructorName,
        IReadOnlyCollection<string> LearningObjectives);

    public sealed record PagedResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);
}
