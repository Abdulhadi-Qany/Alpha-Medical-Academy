using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Discovery;
using AlphaMedicalAcademy.Server.Recommendations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/discovery")]
public sealed class CourseDiscoveryController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IRecommendationProvider recommendationProvider) : ControllerBase
{
    [HttpGet("courses")]
    public async Task<IActionResult> SearchCourses(
        [FromQuery] string? search,
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? subcategoryId,
        [FromQuery] Guid? instructorId,
        [FromQuery] CourseDifficulty? difficulty,
        [FromQuery] string? language,
        [FromQuery] decimal? minimumPrice,
        [FromQuery] decimal? maximumPrice,
        [FromQuery] bool? certificateAvailable,
        [FromQuery] double? minimumRating,
        [FromQuery] DateTimeOffset? publishedFrom,
        [FromQuery] DateTimeOffset? publishedTo,
        [FromQuery] int? minimumDurationMinutes,
        [FromQuery] int? maximumDurationMinutes,
        [FromQuery] bool? freeOnly,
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
        if (minimumRating is < 0 or > 5)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Minimum rating must be between 0 and 5."
            });
        }
        if (minimumDurationMinutes is < 0 || maximumDurationMinutes is < 0
            || (minimumDurationMinutes.HasValue && maximumDurationMinutes.HasValue && minimumDurationMinutes > maximumDurationMinutes))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Duration filters must be non-negative and minimumDurationMinutes cannot exceed maximumDurationMinutes."
            });
        }
        if (!string.IsNullOrWhiteSpace(sort) && sort is not ("newest" or "popular" or "title" or "price-low" or "price-high" or "shortest-duration" or "most-enrolled" or "highest-rated"))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Sort must be newest, popular, title, price-low, price-high, shortest-duration, most-enrolled, or highest-rated."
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

            // Optimized path: SQL Server full-text search (sargable, uses the full-text index).
            // Falls back to a LIKE scan when full-text is unavailable or returns no rows.
            var fullTextIds = await SearchByFullTextAsync(term, cancellationToken);
            if (fullTextIds is { Count: > 0 })
            {
                query = query.Where(course => fullTextIds.Contains(course.Id));
            }
            else
            {
                query = query.Where(course => course.Title.Contains(term)
                    || course.ShortDescription.Contains(term)
                    || course.FullDescription.Contains(term)
                    || (course.Keywords != null && course.Keywords.Contains(term))
                    || course.Department.Name.Contains(term)
                    || course.Category.Name.Contains(term)
                    || (course.Subcategory != null && course.Subcategory.Name.Contains(term))
                    || (course.Instructor != null && (course.Instructor.FirstName + " " + course.Instructor.LastName).Contains(term))
                    || course.Instructors.Any(cohort => (cohort.Instructor.FirstName + " " + cohort.Instructor.LastName).Contains(term))
                    || course.LearningObjectives.Any(objective => objective.Description.Contains(term)));
            }
        }

        if (departmentId.HasValue) query = query.Where(course => course.DepartmentId == departmentId.Value);
        if (categoryId.HasValue) query = query.Where(course => course.CategoryId == categoryId.Value);
        if (subcategoryId.HasValue) query = query.Where(course => course.SubcategoryId == subcategoryId.Value);
        if (instructorId.HasValue)
        {
            query = query.Where(course => course.InstructorUserId == instructorId.Value
                || course.Instructors.Any(ci => ci.InstructorUserId == instructorId.Value));
        }
        if (difficulty.HasValue) query = query.Where(course => course.Difficulty == difficulty.Value);
        if (!string.IsNullOrWhiteSpace(language)) query = query.Where(course => course.Language == language.Trim());
        if (minimumPrice.HasValue) query = query.Where(course => (course.DiscountPrice ?? course.Price) >= minimumPrice.Value);
        if (maximumPrice.HasValue) query = query.Where(course => (course.DiscountPrice ?? course.Price) <= maximumPrice.Value);
        if (certificateAvailable.HasValue) query = query.Where(course => course.CertificateAvailable == certificateAvailable.Value);
        if (minimumDurationMinutes.HasValue) query = query.Where(course => course.DurationMinutes >= minimumDurationMinutes.Value);
        if (maximumDurationMinutes.HasValue) query = query.Where(course => course.DurationMinutes <= maximumDurationMinutes.Value);
        if (freeOnly == true) query = query.Where(course => (course.DiscountPrice ?? course.Price) == 0);
        if (publishedFrom.HasValue) query = query.Where(course => course.PublishedAtUtc >= publishedFrom.Value);
        if (publishedTo.HasValue) query = query.Where(course => course.PublishedAtUtc <= publishedTo.Value);

        // Rating filter: compute average rating per course and filter by minimum
        if (minimumRating.HasValue)
        {
            var ratingAverages = dbContext.CourseReviews
                .GroupBy(review => review.CourseId)
                .Select(g => new { CourseId = g.Key, AvgRating = g.Average(review => (double?)review.Rating) ?? 0 });
            query = from course in query
                    join ra in ratingAverages on course.Id equals ra.CourseId into raGroup
                    from ra in raGroup.DefaultIfEmpty()
                    where ra.AvgRating >= minimumRating.Value
                    select course;
        }

        query = sort switch
        {
            "title" => query.OrderBy(course => course.Title),
            "price-low" => query.OrderBy(course => course.DiscountPrice ?? course.Price).ThenBy(course => course.Title),
            "price-high" => query.OrderByDescending(course => course.DiscountPrice ?? course.Price).ThenBy(course => course.Title),
            "shortest-duration" => query.OrderBy(course => course.DurationMinutes).ThenBy(course => course.Title),
            "most-enrolled" => query.OrderByDescending(course => dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id))
                .ThenByDescending(course => course.CreatedAtUtc),
            "highest-rated" => query.OrderByDescending(course =>
                dbContext.CourseReviews.Where(review => review.CourseId == course.Id)
                    .Average(review => (double?)review.Rating) ?? 0)
                .ThenByDescending(course => course.CreatedAtUtc),
            _ => query.OrderByDescending(course => course.CreatedAtUtc).ThenBy(course => course.Id)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var courses = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(course => new CourseDiscoveryResponse(
                course.Id,
                course.Title,
                course.Slug,
                course.ShortDescription,
                course.ThumbnailUrl,
                course.DepartmentId,
                course.Department.Name,
                course.Department.Slug,
                course.CategoryId,
                course.Category.Name,
                course.Category.Slug,
                course.SubcategoryId,
                course.Subcategory != null ? course.Subcategory.Name : null,
                course.Subcategory != null ? course.Subcategory.Slug : null,
                course.Difficulty.ToString(),
                course.Language,
                course.DurationMinutes,
                course.Price,
                course.DiscountPrice,
                course.CertificateAvailable,
                course.Instructor != null ? course.Instructor.FirstName + " " + course.Instructor.LastName : null,
                dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id),
                dbContext.CourseReviews.Where(review => review.CourseId == course.Id)
                    .Average(review => (double?)review.Rating) ?? 0,
                dbContext.CourseReviews.Count(review => review.CourseId == course.Id),
                course.CreatedAtUtc,
                course.PublishedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedCourseDiscoveryResponse(courses, page, pageSize, totalCount));
    }

    [HttpGet("facets")]
    public async Task<IActionResult> GetFacets(CancellationToken cancellationToken)
    {
        var published = dbContext.Courses.AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published);

        var languages = await published
            .Select(course => course.Language)
            .Distinct()
            .OrderBy(language => language)
            .ToListAsync(cancellationToken);

        var subcategories = await published
            .Where(course => course.SubcategoryId != null)
            .Select(course => new { Id = course.SubcategoryId!.Value, Name = course.Subcategory!.Name, course.CategoryId })
            .Distinct()
            .OrderBy(subcategory => subcategory.Name)
            .ToListAsync(cancellationToken);

        var instructors = await published
            .Where(course => course.InstructorUserId != null && course.Instructor != null)
            .Select(course => new { Id = course.InstructorUserId!.Value, Name = course.Instructor!.FirstName + " " + course.Instructor!.LastName })
            .Distinct()
            .OrderBy(instructor => instructor.Name)
            .ToListAsync(cancellationToken);

        return Ok(new FacetsResponse(
            languages,
            subcategories.Select(subcategory => new FacetOption(subcategory.Id, subcategory.Name, subcategory.CategoryId)).ToList(),
            instructors.Select(instructor => new FacetOption(instructor.Id, instructor.Name, null)).ToList()));
    }

    [HttpGet("featured")]
    public async Task<IActionResult> GetFeaturedCourses(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        return await GetDiscoveryPage(course => course.IsFeatured,
            course => course.DiscountPrice ?? course.Price,
            page, pageSize, cancellationToken);
    }

    [HttpGet("popular")]
    public async Task<IActionResult> GetPopularCourses(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        return await GetDiscoveryPage(course => true,
            course => dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id),
            page, pageSize, cancellationToken);
    }

    [HttpGet("recently-published")]
    public async Task<IActionResult> GetRecentlyPublishedCourses(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        return await GetDiscoveryPage(course => true,
            course => course.PublishedAtUtc,
            page, pageSize, cancellationToken);
    }

    [HttpGet("free")]
    public async Task<IActionResult> GetFreeCourses(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Courses.AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published && course.Price == 0)
            .OrderByDescending(course => course.CreatedAtUtc)
            .ThenBy(course => course.Id);

        var totalCount = await query.CountAsync(cancellationToken);
        var courses = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(_discoveryProjection)
            .ToListAsync(cancellationToken);

        return Ok(new PagedCourseDiscoveryResponse(courses, page, pageSize, totalCount));
    }

    [HttpGet("specialties")]
    public async Task<IActionResult> GetMedicalSpecialties(CancellationToken cancellationToken)
    {
        var specialties = await dbContext.Departments.AsNoTracking()
            .Where(department => department.IsActive
                && department.Courses.Any(course => course.Status == CourseStatus.Published))
            .OrderByDescending(department => department.Courses.Count(course => course.Status == CourseStatus.Published))
            .ThenBy(department => department.Name)
            .Select(department => new SpecialtyResponse(
                department.Id,
                department.Name,
                department.Slug,
                department.Courses.Count(course => course.Status == CourseStatus.Published)))
            .ToListAsync(cancellationToken);

        return Ok(specialties);
    }

    [HttpGet("recommended")]
    [Authorize]
    public async Task<IActionResult> GetRecommendedCourses(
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

        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var recommendations = await recommendationProvider.GetRecommendationsAsync(userId, page, pageSize, cancellationToken);
        return Ok(recommendations);
    }

    private async Task<IActionResult> GetDiscoveryPage(
        Expression<Func<Course, bool>> filter,
        Expression<Func<Course, object>> orderBySelector,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Courses.AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published)
            .Where(filter)
            .OrderByDescending(orderBySelector)
            .ThenBy(course => course.Id);

        var totalCount = await query.CountAsync(cancellationToken);
        var courses = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(_discoveryProjection)
            .ToListAsync(cancellationToken);

        return Ok(new PagedCourseDiscoveryResponse(courses, page, pageSize, totalCount));
    }

    private readonly Expression<Func<Course, CourseDiscoveryResponse>> _discoveryProjection =
        course => new CourseDiscoveryResponse(
            course.Id,
            course.Title,
            course.Slug,
            course.ShortDescription,
            course.ThumbnailUrl,
            course.DepartmentId,
            course.Department.Name,
            course.Department.Slug,
            course.CategoryId,
            course.Category.Name,
            course.Category.Slug,
            course.SubcategoryId,
            course.Subcategory != null ? course.Subcategory.Name : null,
            course.Subcategory != null ? course.Subcategory.Slug : null,
            course.Difficulty.ToString(),
            course.Language,
            course.DurationMinutes,
            course.Price,
            course.DiscountPrice,
            course.CertificateAvailable,
            course.Instructor != null ? course.Instructor.FirstName + " " + course.Instructor.LastName : null,
            dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id),
            dbContext.CourseReviews.Where(review => review.CourseId == course.Id)
                .Average(review => (double?)review.Rating) ?? 0,
            dbContext.CourseReviews.Count(review => review.CourseId == course.Id),
            course.CreatedAtUtc,
            course.PublishedAtUtc);

    private async Task<HashSet<Guid>?> SearchByFullTextAsync(string term, CancellationToken cancellationToken)
    {
        try
        {
            FormattableString sql =
                $"SELECT [KEY] AS CourseId FROM CONTAINSTABLE(dbo.Courses, (Title, ShortDescription, FullDescription, Keywords), {term})";
            var rows = await dbContext.Database
                .SqlQuery<CourseSearchRow>(sql)
                .ToListAsync(cancellationToken);
            return rows.Select(row => row.CourseId).ToHashSet();
        }
        catch (Exception)
        {
            // Full-text index missing, not yet populated, or the term is not full-text compatible.
            // The caller falls back to a LIKE scan so search never fails.
            return null;
        }
    }

    private sealed record CourseSearchRow(Guid CourseId);

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}