using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCaching;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1")]
[ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any, NoStore = false)]
public sealed class CatalogController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("departments")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken)
    {
        var departments = await dbContext.Departments
            .AsNoTracking()
            .Where(department => department.IsActive)
            .OrderBy(department => department.DisplayOrder)
            .ThenBy(department => department.Name)
            .Select(department => new CatalogDepartmentResponse(
                department.Id,
                department.Name,
                department.NameFa,
                department.NamePs,
                department.Slug,
                department.Description,
                department.DescriptionFa,
                department.DescriptionPs,
                department.ImageUrl,
                department.DisplayOrder,
                department.Courses.Count(course => course.Status == CourseStatus.Published),
                department.AcademicPrograms.Where(p => p.IsActive).Select(p => new CatalogAcademicProgramSummaryResponse(
                    p.Id, p.Name, p.NameFa, p.NamePs, p.Slug, p.Description, p.DescriptionFa, p.DescriptionPs, p.IsActive)).ToList()))
            .ToListAsync(cancellationToken);

        return Ok(departments);
    }

    [HttpGet("departments/tree")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetDepartmentTree(CancellationToken cancellationToken)
    {
        var departments = await dbContext.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .Include(d => d.AcademicPrograms)
            .OrderBy(d => d.DisplayOrder)
            .ThenBy(d => d.Name)
            .ToListAsync(cancellationToken);

        return Ok(departments.Select(d => new CatalogDepartmentTreeResponse(
            d.Id, d.Name, d.NameFa, d.NamePs, d.Slug,
            d.Description, d.DescriptionFa, d.DescriptionPs,
            d.ImageUrl, d.DisplayOrder, d.IsActive,
            d.AcademicPrograms.Where(p => p.IsActive).Select(p => new CatalogAcademicProgramSummaryResponse(
                p.Id, p.Name, p.NameFa, p.NamePs, p.Slug, p.Description, p.DescriptionFa, p.DescriptionPs, p.IsActive)).ToList(),
            d.Courses.Count(c => c.Status == CourseStatus.Published)
        )));
    }

    [HttpGet("categories")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await dbContext.CourseCategories
            .AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.DisplayOrder)
            .ThenBy(category => category.Name)
            .Select(category => new CatalogCategoryResponse(
                category.Id,
                category.Name,
                category.NameFa,
                category.NamePs,
                category.Slug,
                category.Description,
                category.DescriptionFa,
                category.DescriptionPs,
                category.CategoryImageUrl,
                category.DisplayOrder,
                category.Courses.Count(course => course.Status == CourseStatus.Published),
category.Subcategories.Where(s => s.IsActive).Select(s => new CatalogSubcategorySummaryResponse(
                    s.Id, s.Name, s.NameFa, s.NamePs, s.Slug, s.Description, s.DescriptionFa, s.DescriptionPs)).ToList()))
            .ToListAsync(cancellationToken);

        return Ok(categories);
    }

    [HttpGet("categories/tree")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetCategoryTree(CancellationToken cancellationToken)
    {
        var categories = await dbContext.CourseCategories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Include(c => c.ChildCategories)
            .Include(c => c.Subcategories)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var roots = categories.Where(c => c.ParentCategoryId == null).ToList();
        var lookup = categories.ToDictionary(c => c.Id);

        return Ok(roots.Select(c => BuildCategoryTree(c, lookup)));
    }

    [HttpGet("course-types")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetCourseTypes(CancellationToken cancellationToken)
    {
        var types = await dbContext.CourseTypes
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.DisplayOrder)
            .ThenBy(t => t.Name)
            .Select(t => new CatalogCourseTypeResponse(
                t.Id, t.Name, t.NameFa, t.NamePs, t.Slug,
                t.Description, t.DescriptionFa, t.DescriptionPs,
                t.IsActive, t.DisplayOrder,
                t.Courses.Count(c => c.Status == CourseStatus.Published)))
            .ToListAsync(cancellationToken);

        return Ok(types);
    }

    [HttpGet("subcategories")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "categoryId" })]
    public async Task<IActionResult> GetSubcategories(
        [FromQuery] Guid? categoryId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CourseSubcategories
            .AsNoTracking()
            .Where(s => s.IsActive);
        if (categoryId.HasValue) query = query.Where(s => s.CategoryId == categoryId.Value);

        var subs = await query
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .Select(s => new CatalogSubcategoryResponse(
                s.Id, s.Name, s.NameFa, s.NamePs, s.Slug,
                s.Description, s.DescriptionFa, s.DescriptionPs,
                s.CategoryId, s.Category.Name,
                s.IsActive, s.DisplayOrder,
                s.Courses.Count(c => c.Status == CourseStatus.Published)))
            .ToListAsync(cancellationToken);

        return Ok(subs);
    }

    [HttpGet("academic-programs")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "departmentId" })]
    public async Task<IActionResult> GetAcademicPrograms(
        [FromQuery] Guid? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CourseAcademicPrograms
            .AsNoTracking()
            .Where(p => p.IsActive);
        if (departmentId.HasValue) query = query.Where(p => p.DepartmentId == departmentId.Value);

        var programs = await query
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.Name)
            .Select(p => new CatalogAcademicProgramResponse(
                p.Id, p.Name, p.NameFa, p.NamePs, p.Slug,
                p.Description, p.DescriptionFa, p.DescriptionPs,
                p.DepartmentId, p.Department.Name,
                p.ProgramImageUrl, p.DurationYears, p.TotalCredits,
                p.IsActive, p.DisplayOrder,
                p.Courses.Count(c => c.Status == CourseStatus.Published)))
            .ToListAsync(cancellationToken);

        return Ok(programs);
    }

    [HttpGet("tags")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "type" })]
    public async Task<IActionResult> GetTags(
        [FromQuery] TagType? type = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tags
            .AsNoTracking()
            .Where(t => t.IsActive && !t.IsSystem);
        if (type.HasValue) query = query.Where(t => t.Type == type.Value);

        var tags = await query
            .OrderBy(t => t.DisplayOrder)
            .ThenBy(t => t.Name)
            .Select(t => new CatalogTagResponse(
                t.Id, t.Name, t.NameFa, t.NamePs, t.Slug,
                t.Description, t.DescriptionFa, t.DescriptionPs,
                t.Type, t.Color, t.IsActive, t.DisplayOrder,
                t.CourseTags.Count(ct => ct.Course.Status == CourseStatus.Published)))
            .ToListAsync(cancellationToken);

        return Ok(tags);
    }

    [HttpGet("tags/types")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public IActionResult GetTagTypes()
    {
        return Ok(Enum.GetValues<TagType>().Select(t => new { value = t.ToString(), label = t.ToString() }));
    }

    [HttpGet("departments/{id:guid}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetDepartment(Guid id, CancellationToken cancellationToken)
    {
        var department = await dbContext.Departments
            .AsNoTracking()
            .Where(d => d.IsActive && d.Id == id)
            .Include(d => d.AcademicPrograms.Where(p => p.IsActive))
            .Include(d => d.Courses.Where(c => c.Status == CourseStatus.Published))
            .Select(d => new CatalogDepartmentDetailResponse(
                d.Id, d.Name, d.NameFa, d.NamePs, d.Slug,
                d.Description, d.DescriptionFa, d.DescriptionPs,
                d.ImageUrl, d.DisplayOrder,
                d.Courses.Count(c => c.Status == CourseStatus.Published),
                d.AcademicPrograms.Where(p => p.IsActive).Select(p => new CatalogAcademicProgramSummaryResponse(
                    p.Id, p.Name, p.NameFa, p.NamePs, p.Slug, p.Description, p.DescriptionFa, p.DescriptionPs, p.IsActive)).ToList(),
                d.Courses.Where(c => c.Status == CourseStatus.Published).Select(c => new CatalogCourseSummaryResponse(
                    c.Id, c.Title, c.Slug, c.ShortDescription, c.ThumbnailUrl,
                    c.DepartmentId, c.Department.Name, c.Department.Slug, c.Category.Name,
                    c.Difficulty.ToString(), c.Language, c.DurationMinutes, c.Price, c.DiscountPrice,
                    c.CertificateAvailable, c.Instructor == null ? null : c.Instructor.FirstName + " " + c.Instructor.LastName,
                    dbContext.Enrollments.Count(e => e.CourseId == c.Id),
                    dbContext.CourseReviews.Where(r => r.CourseId == c.Id).Average(r => (double?)r.Rating) ?? 0,
                    dbContext.CourseReviews.Count(r => r.CourseId == c.Id))).ToList()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return department is null ? NotFound() : Ok(department);
    }

    [HttpGet("categories/{id:guid}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetCategory(Guid id, CancellationToken cancellationToken)
    {
        var category = await dbContext.CourseCategories
            .AsNoTracking()
            .Where(c => c.IsActive && c.Id == id)
            .Include(c => c.ParentCategory)
            .Include(c => c.ChildCategories.Where(child => child.IsActive))
            .Include(c => c.Subcategories.Where(s => s.IsActive))
            .Include(c => c.Courses.Where(course => course.Status == CourseStatus.Published))
            .Select(c => new CatalogCategoryDetailResponse(
                c.Id, c.Name, c.NameFa, c.NamePs, c.Slug,
                c.Description, c.DescriptionFa, c.DescriptionPs,
                c.CategoryImageUrl, c.MetaTitle, c.MetaDescription, c.MetaKeywords,
                c.DisplayOrder,
                c.ParentCategoryId, c.ParentCategory != null ? c.ParentCategory.Name : null,
                c.ChildCategories.Where(child => child.IsActive).Select(child => new CatalogCategorySummaryResponse(
                    child.Id, child.Name, child.NameFa, child.NamePs, child.Slug,
                    child.Description, child.DisplayOrder, child.IsActive)).ToList(),
                c.Subcategories.Where(s => s.IsActive).Select(s => new CatalogSubcategorySummaryResponse(
                    s.Id, s.Name, s.NameFa, s.NamePs, s.Slug, s.Description, s.DescriptionFa, s.DescriptionPs)).ToList(),
                c.Courses.Where(course => course.Status == CourseStatus.Published).Select(course => new CatalogCourseSummaryResponse(
                    course.Id, course.Title, course.Slug, course.ShortDescription, course.ThumbnailUrl,
                    course.DepartmentId, course.Department.Name, course.Department.Slug, course.Category.Name,
                    course.Difficulty.ToString(), course.Language, course.DurationMinutes, course.Price, course.DiscountPrice,
                    course.CertificateAvailable, course.Instructor == null ? null : course.Instructor.FirstName + " " + course.Instructor.LastName,
                    dbContext.Enrollments.Count(e => e.CourseId == course.Id),
                    dbContext.CourseReviews.Where(r => r.CourseId == course.Id).Average(r => (double?)r.Rating) ?? 0,
                    dbContext.CourseReviews.Count(r => r.CourseId == course.Id))).ToList()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return category is null ? NotFound() : Ok(category);
    }

    [HttpGet("subcategories/{id:guid}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetSubcategory(Guid id, CancellationToken cancellationToken)
    {
        var subcategory = await dbContext.CourseSubcategories
            .AsNoTracking()
            .Where(s => s.IsActive && s.Id == id)
            .Include(s => s.Category)
            .Include(s => s.Courses.Where(c => c.Status == CourseStatus.Published))
            .Select(s => new CatalogSubcategoryDetailResponse(
                s.Id, s.Name, s.NameFa, s.NamePs, s.Slug,
                s.Description, s.DescriptionFa, s.DescriptionPs,
                s.CategoryId, s.Category.Name,
                s.DisplayOrder,
                s.Courses.Where(c => c.Status == CourseStatus.Published).Select(c => new CatalogCourseSummaryResponse(
                    c.Id, c.Title, c.Slug, c.ShortDescription, c.ThumbnailUrl,
                    c.DepartmentId, c.Department.Name, c.Department.Slug, c.Category.Name,
                    c.Difficulty.ToString(), c.Language, c.DurationMinutes, c.Price, c.DiscountPrice,
                    c.CertificateAvailable, c.Instructor == null ? null : c.Instructor.FirstName + " " + c.Instructor.LastName,
                    dbContext.Enrollments.Count(e => e.CourseId == c.Id),
                    dbContext.CourseReviews.Where(r => r.CourseId == c.Id).Average(r => (double?)r.Rating) ?? 0,
                    dbContext.CourseReviews.Count(r => r.CourseId == c.Id))).ToList()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return subcategory is null ? NotFound() : Ok(subcategory);
    }

    [HttpGet("academic-programs/{id:guid}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetAcademicProgram(Guid id, CancellationToken cancellationToken)
    {
        var program = await dbContext.CourseAcademicPrograms
            .AsNoTracking()
            .Where(p => p.IsActive && p.Id == id)
            .Include(p => p.Department)
            .Include(p => p.Courses.Where(c => c.Status == CourseStatus.Published))
            .Select(p => new CatalogAcademicProgramDetailResponse(
                p.Id, p.Name, p.NameFa, p.NamePs, p.Slug,
                p.Description, p.DescriptionFa, p.DescriptionPs,
                p.DepartmentId, p.Department.Name,
                p.ProgramImageUrl, p.DurationYears, p.TotalCredits,
                p.DisplayOrder,
                p.Courses.Where(c => c.Status == CourseStatus.Published).Select(c => new CatalogCourseSummaryResponse(
                    c.Id, c.Title, c.Slug, c.ShortDescription, c.ThumbnailUrl,
                    c.DepartmentId, c.Department.Name, c.Department.Slug, c.Category.Name,
                    c.Difficulty.ToString(), c.Language, c.DurationMinutes, c.Price, c.DiscountPrice,
                    c.CertificateAvailable, c.Instructor == null ? null : c.Instructor.FirstName + " " + c.Instructor.LastName,
                    dbContext.Enrollments.Count(e => e.CourseId == c.Id),
                    dbContext.CourseReviews.Where(r => r.CourseId == c.Id).Average(r => (double?)r.Rating) ?? 0,
                    dbContext.CourseReviews.Count(r => r.CourseId == c.Id))).ToList()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return program is null ? NotFound() : Ok(program);
    }

    [HttpGet("course-types/{id:guid}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetCourseType(Guid id, CancellationToken cancellationToken)
    {
        var type = await dbContext.CourseTypes
            .AsNoTracking()
            .Where(t => t.IsActive && t.Id == id)
            .Include(t => t.Courses.Where(c => c.Status == CourseStatus.Published))
            .Select(t => new CatalogCourseTypeDetailResponse(
                t.Id, t.Name, t.NameFa, t.NamePs, t.Slug,
                t.Description, t.DescriptionFa, t.DescriptionPs,
                t.DisplayOrder,
                t.Courses.Where(c => c.Status == CourseStatus.Published).Select(c => new CatalogCourseSummaryResponse(
                    c.Id, c.Title, c.Slug, c.ShortDescription, c.ThumbnailUrl,
                    c.DepartmentId, c.Department.Name, c.Department.Slug, c.Category.Name,
                    c.Difficulty.ToString(), c.Language, c.DurationMinutes, c.Price, c.DiscountPrice,
                    c.CertificateAvailable, c.Instructor == null ? null : c.Instructor.FirstName + " " + c.Instructor.LastName,
                    dbContext.Enrollments.Count(e => e.CourseId == c.Id),
                    dbContext.CourseReviews.Where(r => r.CourseId == c.Id).Average(r => (double?)r.Rating) ?? 0,
                    dbContext.CourseReviews.Count(r => r.CourseId == c.Id))).ToList()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return type is null ? NotFound() : Ok(type);
    }

    [HttpGet("tags/{id:guid}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetTag(Guid id, CancellationToken cancellationToken)
    {
        var tag = await dbContext.Tags
            .AsNoTracking()
            .Where(t => t.IsActive && !t.IsSystem && t.Id == id)
            .Include(t => t.CourseTags.Where(ct => ct.Course.Status == CourseStatus.Published))
            .Select(t => new CatalogTagDetailResponse(
                t.Id, t.Name, t.NameFa, t.NamePs, t.Slug,
                t.Description, t.DescriptionFa, t.DescriptionPs,
                t.Type, t.Color, t.DisplayOrder,
t.CourseTags.Where(ct => ct.Course.Status == CourseStatus.Published).Select(ct => new CatalogCourseSummaryResponse(
                    ct.Course.Id, ct.Course.Title, ct.Course.Slug, ct.Course.ShortDescription, ct.Course.ThumbnailUrl,
                    ct.Course.DepartmentId, ct.Course.Department.Name, ct.Course.Department.Slug, ct.Course.Category.Name,
                    ct.Course.Difficulty.ToString(), ct.Course.Language, ct.Course.DurationMinutes, ct.Course.Price, ct.Course.DiscountPrice,
                    ct.Course.CertificateAvailable, ct.Course.Instructor == null ? null : ct.Course.Instructor.FirstName + " " + ct.Course.Instructor.LastName,
                    dbContext.Enrollments.Count(e => e.CourseId == ct.Course.Id),
                    dbContext.CourseReviews.Where(r => r.CourseId == ct.Course.Id).Average(r => (double?)r.Rating) ?? 0,
                    dbContext.CourseReviews.Count(r => r.CourseId == ct.Course.Id))).ToList()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return tag is null ? NotFound() : Ok(tag);
    }

    private CatalogCategoryTreeResponse BuildCategoryTree(CourseCategory category, Dictionary<Guid, CourseCategory> lookup)
    {
        var children = lookup.Values
            .Where(c => c.ParentCategoryId == category.Id && c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => BuildCategoryTree(c, lookup))
            .ToList();

        return new CatalogCategoryTreeResponse(
            category.Id, category.Name, category.NameFa, category.NamePs, category.Slug,
            category.Description, category.DescriptionFa, category.DescriptionPs,
            category.CategoryImageUrl, category.MetaTitle, category.MetaDescription, category.MetaKeywords,
            category.DisplayOrder, category.IsActive, children,
            category.Courses.Count(c => c.Status == CourseStatus.Published), children.Count,
            category.Subcategories.Where(s => s.IsActive).Select(s => new CatalogSubcategorySummaryResponse(
                s.Id, s.Name, s.NameFa, s.NamePs, s.Slug, s.Description, s.DescriptionFa, s.DescriptionPs)).ToList()
        );
    }

    [HttpGet("courses")]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any, VaryByQueryKeys = new[] { "search", "departmentId", "categoryId", "subcategoryId", "courseTypeId", "academicProgramId", "tagId", "instructorId", "difficulty", "language", "minimumPrice", "maximumPrice", "certificateAvailable", "minimumRating", "publishedFrom", "publishedTo", "minimumDurationMinutes", "maximumDurationMinutes", "freeOnly", "sort", "page", "pageSize" })]
    public async Task<IActionResult> GetCourses(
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

        query = sort switch
        {
            "title" => query.OrderBy(course => course.Title),
            "price-low" => query.OrderBy(course => course.DiscountPrice ?? course.Price).ThenBy(course => course.Title),
            "price-high" => query.OrderByDescending(course => course.DiscountPrice ?? course.Price).ThenBy(course => course.Title),
            "popular" => query.OrderByDescending(course => dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id))
                .ThenByDescending(course => course.CreatedAtUtc),
            "shortest-duration" => query.OrderBy(course => course.DurationMinutes).ThenBy(course => course.Title),
            "most-enrolled" => query.OrderByDescending(course => dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id))
                .ThenByDescending(course => course.CreatedAtUtc),
            "highest-rated" => query.OrderByDescending(course => dbContext.CourseReviews.Where(r => r.CourseId == course.Id).Average(r => (double?)r.Rating) ?? 0)
                .ThenByDescending(course => course.CreatedAtUtc),
            _ => query.OrderByDescending(course => course.CreatedAtUtc).ThenBy(course => course.Id)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var courses = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(course => new CatalogCourseSummaryResponse(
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
                dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id),
                dbContext.CourseReviews.Where(review => review.CourseId == course.Id)
                    .Average(review => (double?)review.Rating) ?? 0,
                dbContext.CourseReviews.Count(review => review.CourseId == course.Id)))
            .ToListAsync(cancellationToken);

        return Ok(new CatalogPagedResponse<CatalogCourseSummaryResponse>(courses, page, pageSize, totalCount));
    }

    [HttpGet("courses/{slug}")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> GetCourse(string slug, CancellationToken cancellationToken)
    {
        var studentId = TryGetStudentId();
        var course = await dbContext.Courses.AsNoTracking()
            .Where(candidate => candidate.Status == CourseStatus.Published && candidate.Slug == slug)
            .Select(candidate => new CatalogCourseDetailResponse(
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
                candidate.LearningObjectives.OrderBy(objective => objective.Position).Select(objective => objective.Description).ToArray(),
                candidate.Prerequisites
                    .Where(p => p.RequiredCourse != null && p.RequiredCourse.Status == CourseStatus.Published)
                    .Select(p => new CoursePrerequisiteResponse(
                        p.RequiredCourse!.Id,
                        p.RequiredCourse.Title,
                        p.RequiredCourse.Slug,
                        p.RequiredCourse.ShortDescription,
                        p.RequiredCourse.ThumbnailUrl,
                        p.IsMandatory)).ToArray(),
                candidate.Instructors
                    .Where(ci => ci.Instructor != null)
                    .Select(ci => new InstructorDetailResponse(
                        ci.Instructor.Id,
                        ci.Instructor.FirstName + " " + ci.Instructor.LastName,
                        (ci.Instructor.ProfessionalBiography != null ? ci.Instructor.ProfessionalBiography : ci.Instructor.Biography) != null
                            ? ((ci.Instructor.ProfessionalBiography ?? ci.Instructor.Biography)!.Split('\n')[0])
                            : string.Empty,
                        ci.Instructor.ProfileImageUrl,
                        ci.Role.ToString(),
                        ci.IsCourseOwner)).ToArray(),
                dbContext.Courses.AsNoTracking()
                    .Where(c => c.Status == CourseStatus.Published && c.Id != candidate.Id && c.CategoryId == candidate.CategoryId)
                    .OrderByDescending(c => c.PublishedAtUtc)
                    .Take(4)
                    .Select(c => new RelatedCourseResponse(
                        c.Id,
                        c.Title,
                        c.Slug,
                        c.ShortDescription,
                        c.ThumbnailUrl,
                        c.Difficulty.ToString(),
                        c.DurationMinutes,
                        c.Price,
                        c.DiscountPrice,
                        c.CertificateAvailable)).ToArray(),
                candidate.MetaTitle,
                candidate.MetaDescription,
                candidate.CourseTags
                    .Where(ct => ct.Tag.IsActive && !ct.Tag.IsSystem)
                    .Select(ct => new TagSummaryResponse(
                        ct.Tag.Id, ct.Tag.Name, ct.Tag.NameFa, ct.Tag.NamePs, ct.Tag.Slug,
                        ct.Tag.Type, ct.Tag.Color)).ToArray(),
                candidate.TargetAudience,
                candidate.Faqs
                    .OrderBy(f => f.SortOrder)
                    .Select(f => new CourseFaqResponse(f.Question, f.Answer, f.SortOrder)).ToArray(),
                candidate.MaxCapacity,
                candidate.EnrollmentStartUtc,
                candidate.EnrollmentEndUtc,
                candidate.CourseStartUtc,
                candidate.CourseEndUtc,
                studentId.HasValue
                    ? dbContext.CourseWaitlists.AsNoTracking()
                        .Where(w => w.CourseId == candidate.Id && w.StudentUserId == studentId.Value && w.Status == WaitlistStatus.Waiting)
                        .Select(w => (int?)w.Position)
                        .FirstOrDefault()
                    : null,
                dbContext.Enrollments.AsNoTracking()
                    .Count(e => e.CourseId == candidate.Id && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))))
            .SingleOrDefaultAsync(cancellationToken);

        return course is null ? NotFound() : Ok(course);
    }

    private Guid? TryGetStudentId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(userId, out var id) ? id : null;
    }

public sealed record PagedResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);

    // Enhanced Department response
    public sealed record CatalogDepartmentResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? ImageUrl, int DisplayOrder,
        int PublishedCourseCount,
        IReadOnlyCollection<CatalogAcademicProgramSummaryResponse> AcademicPrograms);

    public sealed record CatalogAcademicProgramSummaryResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs, bool IsActive);

    // Department tree
    public sealed record CatalogDepartmentTreeResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? ImageUrl, int DisplayOrder, bool IsActive,
        IReadOnlyCollection<CatalogAcademicProgramSummaryResponse> AcademicPrograms,
        int PublishedCourseCount);

    // Enhanced Category response
    public sealed record CatalogCategoryResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? CategoryImageUrl, int DisplayOrder,
        int PublishedCourseCount,
        IReadOnlyCollection<CatalogSubcategorySummaryResponse> Subcategories);

    public sealed record CatalogSubcategorySummaryResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs);

    // Category tree
    public sealed record CatalogCategoryTreeResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder, bool IsActive,
        IReadOnlyCollection<CatalogCategoryTreeResponse> Children,
        int PublishedCourseCount, int ChildCount,
        IReadOnlyCollection<CatalogSubcategorySummaryResponse> Subcategories);

    // Course types
    public sealed record CatalogCourseTypeResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        bool IsActive, int DisplayOrder, int PublishedCourseCount);

    // Subcategories
    public sealed record CatalogSubcategoryResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid CategoryId, string CategoryName,
        bool IsActive, int DisplayOrder, int PublishedCourseCount);

    // Academic programs
    public sealed record CatalogAcademicProgramResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid DepartmentId, string DepartmentName,
        string? ProgramImageUrl, int DurationYears, int TotalCredits,
        bool IsActive, int DisplayOrder, int PublishedCourseCount);

    // Tags
    public sealed record CatalogTagResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        TagType Type, string Color, bool IsActive, int DisplayOrder, int PublishedCourseCount);

    // Course responses
    public sealed record CatalogCourseSummaryResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string? ThumbnailUrl,
        Guid DepartmentId, string Department, string DepartmentSlug, string Category, string Difficulty, string Language,
        int DurationMinutes, decimal Price, decimal? DiscountPrice, bool CertificateAvailable, string? InstructorName,
        int EnrollmentCount, double AverageRating, int ReviewCount);

    public sealed record CatalogCourseDetailResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string FullDescription,
        string? ThumbnailUrl, string? PromotionalVideoUrl, Guid DepartmentId, string Department, string DepartmentSlug,
        string Category, string Difficulty, string Language, int DurationMinutes, decimal Price,
        decimal? DiscountPrice, bool CertificateAvailable, string? InstructorName,
        IReadOnlyCollection<string> LearningObjectives,
        IReadOnlyCollection<CoursePrerequisiteResponse> Prerequisites,
        IReadOnlyCollection<InstructorDetailResponse> Instructors,
        IReadOnlyCollection<RelatedCourseResponse> RelatedCourses,
        string? MetaTitle,
        string? MetaDescription,
        IReadOnlyCollection<TagSummaryResponse> Tags,
        string? TargetAudience,
        IReadOnlyCollection<CourseFaqResponse> Faqs,
        int? MaxCapacity,
        DateTimeOffset? EnrollmentStartUtc,
        DateTimeOffset? EnrollmentEndUtc,
        DateTimeOffset? CourseStartUtc,
        DateTimeOffset? CourseEndUtc,
        int? WaitlistPosition,
        int ActiveEnrollmentCount);

    public sealed record CourseFaqResponse(string Question, string Answer, int SortOrder);

    // Detail responses for public pages
    public sealed record CatalogDepartmentDetailResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? ImageUrl, int DisplayOrder,
        int PublishedCourseCount,
        IReadOnlyCollection<CatalogAcademicProgramSummaryResponse> AcademicPrograms,
        IReadOnlyCollection<CatalogCourseSummaryResponse> Courses);

    public sealed record CatalogCategorySummaryResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, int DisplayOrder, bool IsActive);

    public sealed record CatalogCategoryDetailResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder,
        Guid? ParentCategoryId, string? ParentCategoryName,
        IReadOnlyCollection<CatalogCategorySummaryResponse> ChildCategories,
        IReadOnlyCollection<CatalogSubcategorySummaryResponse> Subcategories,
        IReadOnlyCollection<CatalogCourseSummaryResponse> Courses);

    public sealed record CatalogSubcategoryDetailResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid CategoryId, string CategoryName,
        int DisplayOrder,
        IReadOnlyCollection<CatalogCourseSummaryResponse> Courses);

    public sealed record CatalogAcademicProgramDetailResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid DepartmentId, string DepartmentName,
        string? ProgramImageUrl, int DurationYears, int TotalCredits,
        int DisplayOrder,
        IReadOnlyCollection<CatalogCourseSummaryResponse> Courses);

    public sealed record CatalogCourseTypeDetailResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        int DisplayOrder,
        IReadOnlyCollection<CatalogCourseSummaryResponse> Courses);

    public sealed record CatalogTagDetailResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        TagType Type, string Color, int DisplayOrder,
        IReadOnlyCollection<CatalogCourseSummaryResponse> Courses);

    public sealed record TagSummaryResponse(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        TagType Type, string Color);

    public sealed record CoursePrerequisiteResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string? ThumbnailUrl, bool IsRequired);

    public sealed record InstructorDetailResponse(
        Guid Id, string Name, string Headline, string? AvatarUrl, string Role, bool IsCourseOwner);

    public sealed record RelatedCourseResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string? ThumbnailUrl,
        string Difficulty, int DurationMinutes, decimal Price, decimal? DiscountPrice, bool CertificateAvailable);

    public sealed record CatalogPagedResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);
}
