using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Common;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Discovery;
using AlphaMedicalAcademy.Server.Recommendations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCaching;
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
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "search", "departmentId", "categoryId", "subcategoryId", "courseTypeId", "academicProgramId", "tagId", "instructorId", "difficulty", "language", "minimumPrice", "maximumPrice", "certificateAvailable", "minimumRating", "publishedFrom", "publishedTo", "minimumDurationMinutes", "maximumDurationMinutes", "freeOnly", "sort", "page", "pageSize" })]
    public async Task<IActionResult> SearchCourses(
        [FromQuery] string? search,
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? subcategoryId,
        [FromQuery] Guid? courseTypeId,
        [FromQuery] Guid? academicProgramId,
        [FromQuery] Guid? tagId,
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

            // Expand search term with synonyms
            var searchTerms = await ExpandSearchTermsAsync(term, cancellationToken);

            // Optimized path: SQL Server full-text search (sargable, uses the full-text index).
            // Falls back to a LIKE scan when full-text is unavailable or returns no rows.
            var fullTextIds = await SearchByFullTextAsync(term, cancellationToken);
            if (fullTextIds is { Count: > 0 })
            {
                query = query.Where(course => fullTextIds.Contains(course.Id));
            }
            else
            {
                // Build OR conditions for all search terms (original + synonyms)
                var predicate = PredicateBuilder.False<Course>();
                foreach (var searchTerm in searchTerms)
                {
                    var localTerm = searchTerm;
                    predicate = predicate.Or(course => course.Title.Contains(localTerm)
                        || course.ShortDescription.Contains(localTerm)
                        || course.FullDescription.Contains(localTerm)
                        || (course.Keywords != null && course.Keywords.Contains(localTerm))
                        || course.Department.Name.Contains(localTerm)
                        || course.Category.Name.Contains(localTerm)
                        || (course.Subcategory != null && course.Subcategory.Name.Contains(localTerm))
                        || (course.Instructor != null && (course.Instructor.FirstName + " " + course.Instructor.LastName).Contains(localTerm))
                        || course.Instructors.Any(cohort => (cohort.Instructor.FirstName + " " + cohort.Instructor.LastName).Contains(localTerm))
                        || course.LearningObjectives.Any(objective => objective.Description.Contains(localTerm)));
                }
                query = query.Where(predicate);
            }
        }

        if (departmentId.HasValue) query = query.Where(course => course.DepartmentId == departmentId.Value);
        if (categoryId.HasValue) query = query.Where(course => course.CategoryId == categoryId.Value);
        if (subcategoryId.HasValue) query = query.Where(course => course.SubcategoryId == subcategoryId.Value);
        if (courseTypeId.HasValue) query = query.Where(course => course.CourseTypeEntityId == courseTypeId.Value);
        if (academicProgramId.HasValue) query = query.Where(course => course.AcademicProgramId == academicProgramId.Value);
        if (tagId.HasValue) query = query.Where(course => course.CourseTags.Any(ct => ct.TagId == tagId.Value));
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
            .Select(c => new CourseDiscoveryResponse(
                c.Id,
                c.Title,
                c.Slug,
                c.ShortDescription,
                c.ThumbnailUrl,
                c.DepartmentId,
                c.Department.Name,
                c.Department.Slug,
                c.CategoryId,
                c.Category.Name,
                c.Category.Slug,
                c.SubcategoryId,
                c.Subcategory != null ? c.Subcategory.Name : null,
                c.Subcategory != null ? c.Subcategory.Slug : null,
                c.Difficulty.ToString(),
                c.Language,
                c.DurationMinutes,
                c.Price,
                c.DiscountPrice,
                c.CertificateAvailable,
                c.Instructor != null ? c.Instructor.FirstName + " " + c.Instructor.LastName : null,
                dbContext.Enrollments.Count(e => e.CourseId == c.Id),
                dbContext.CourseReviews.Where(r => r.CourseId == c.Id).Average(r => (double?)r.Rating) ?? 0,
                dbContext.CourseReviews.Count(r => r.CourseId == c.Id),
                c.CreatedAtUtc,
                c.PublishedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedCourseDiscoveryResponse(courses, page, pageSize, totalCount));
    }

    [HttpGet("facets")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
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
            .Select(course => new { course.Subcategory!.Id, course.Subcategory.Name, course.Subcategory.CategoryId })
            .Distinct()
            .OrderBy(s => s.Name)
            .Select(s => new FacetOption(s.Id, s.Name, s.CategoryId))
            .ToListAsync(cancellationToken);

        var instructors = await published
            .Where(course => course.InstructorUserId != null)
            .Select(course => new { course.Instructor!.Id, course.Instructor.FirstName, course.Instructor.LastName })
            .Distinct()
            .OrderBy(i => i.FirstName).ThenBy(i => i.LastName)
            .Select(i => new FacetOption(i.Id, i.FirstName + " " + i.LastName, null))
            .ToListAsync(cancellationToken);

        return Ok(new FacetsResponse(
            languages,
            subcategories,
            instructors));
    }

    [HttpGet("featured")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "page", "pageSize" })]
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
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "page", "pageSize" })]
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
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "page", "pageSize" })]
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
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "page", "pageSize" })]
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
            .Select(c => new CourseDiscoveryResponse(
                c.Id,
                c.Title,
                c.Slug,
                c.ShortDescription,
                c.ThumbnailUrl,
                c.DepartmentId,
                c.Department.Name,
                c.Department.Slug,
                c.CategoryId,
                c.Category.Name,
                c.Category.Slug,
                c.SubcategoryId,
                c.Subcategory != null ? c.Subcategory.Name : null,
                c.Subcategory != null ? c.Subcategory.Slug : null,
                c.Difficulty.ToString(),
                c.Language,
                c.DurationMinutes,
                c.Price,
                c.DiscountPrice,
                c.CertificateAvailable,
                c.Instructor != null ? c.Instructor.FirstName + " " + c.Instructor.LastName : null,
                dbContext.Enrollments.Count(e => e.CourseId == c.Id),
                dbContext.CourseReviews.Where(r => r.CourseId == c.Id).Average(r => (double?)r.Rating) ?? 0,
                dbContext.CourseReviews.Count(r => r.CourseId == c.Id),
                c.CreatedAtUtc,
                c.PublishedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedCourseDiscoveryResponse(courses, page, pageSize, totalCount));
    }

    [HttpGet("specialties")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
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
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "page", "pageSize" })]
    public async Task<IActionResult> GetRecommendedCourses(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var recommended = await recommendationProvider.GetRecommendationsAsync(studentId, pageSize, page, cancellationToken);

        return Ok(recommended);
    }

    private async Task<IActionResult> GetDiscoveryPage(
        Expression<Func<Course, bool>> filter,
        Expression<Func<Course, object>> orderBy,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Courses.AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published)
            .Where(filter);

        var totalCount = await query.CountAsync(cancellationToken);
        var courses = await query
            .OrderByDescending(orderBy)
            .ThenBy(course => course.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CourseDiscoveryResponse(
                c.Id,
                c.Title,
                c.Slug,
                c.ShortDescription,
                c.ThumbnailUrl,
                c.DepartmentId,
                c.Department.Name,
                c.Department.Slug,
                c.CategoryId,
                c.Category.Name,
                c.Category.Slug,
                c.SubcategoryId,
                c.Subcategory != null ? c.Subcategory.Name : null,
                c.Subcategory != null ? c.Subcategory.Slug : null,
                c.Difficulty.ToString(),
                c.Language,
                c.DurationMinutes,
                c.Price,
                c.DiscountPrice,
                c.CertificateAvailable,
                c.Instructor != null ? c.Instructor.FirstName + " " + c.Instructor.LastName : null,
                dbContext.Enrollments.Count(e => e.CourseId == c.Id),
                dbContext.CourseReviews.Where(r => r.CourseId == c.Id).Average(r => (double?)r.Rating) ?? 0,
                dbContext.CourseReviews.Count(r => r.CourseId == c.Id),
                c.CreatedAtUtc,
                c.PublishedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedCourseDiscoveryResponse(courses, page, pageSize, totalCount));
    }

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

    private async Task<List<string>> ExpandSearchTermsAsync(string term, CancellationToken cancellationToken)
    {
        var terms = new List<string> { term.ToLowerInvariant() };

        // Look up synonyms for the search term
        var synonyms = await dbContext.SearchSynonyms
            .AsNoTracking()
            .Where(s => s.Term.ToLower() == term.ToLower() || s.Synonym.ToLower() == term.ToLower())
            .Select(s => new { s.Term, s.Synonym, s.IsBidirectional })
            .ToListAsync(cancellationToken);

        foreach (var syn in synonyms)
        {
            if (syn.Term.Equals(term, StringComparison.OrdinalIgnoreCase))
            {
                terms.Add(syn.Synonym.ToLowerInvariant());
            }
            else if (syn.Synonym.Equals(term, StringComparison.OrdinalIgnoreCase))
            {
                terms.Add(syn.Term.ToLowerInvariant());
            }
        }

        return terms.Distinct().ToList();
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}