using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.RegularExpressions;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/catalog")]
[Authorize(Policy = PermissionCatalog.CoursesManage)]
public sealed class AdminCatalogController(ApplicationDbContext dbContext, ICacheInvalidationService cacheInvalidation) : ControllerBase
{
    private static readonly Regex SlugPattern = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    [HttpGet("departments")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken) =>
        Ok(await dbContext.Departments.AsNoTracking().OrderBy(item => item.Name)
            .Select(item => new DepartmentResponse(item.Id, item.Name, item.Slug, item.Description, item.IsActive))
            .ToListAsync(cancellationToken));

    [HttpPost("departments")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> CreateDepartment(DepartmentRequest request, CancellationToken cancellationToken)
    {
        if (!SlugPattern.IsMatch(request.Slug)) return InvalidSlug();
        var name = request.Name.Trim();
        var slug = request.Slug.Trim();
        if (await dbContext.Departments.AnyAsync(item => item.Name == name || item.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A department with this name or slug already exists." });

        var department = new Department { Id = Guid.NewGuid(), Name = name, Slug = slug, Description = request.Description.Trim() };
        dbContext.Departments.Add(department);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/departments", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);
        return Created($"/api/v1/admin/catalog/departments/{department.Id}", new DepartmentResponse(department.Id, department.Name, department.Slug, department.Description, department.IsActive));
    }

    [HttpPut("departments/{id:guid}")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> UpdateDepartment(Guid id, DepartmentRequest request, CancellationToken cancellationToken)
    {
        if (!SlugPattern.IsMatch(request.Slug)) return InvalidSlug();
        var department = await dbContext.Departments.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (department is null) return NotFound();
        var name = request.Name.Trim();
        var slug = request.Slug.Trim();
        if (await dbContext.Departments.AnyAsync(item => item.Id != id && (item.Name == name || item.Slug == slug), cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A department with this name or slug already exists." });

        department.Name = name;
        department.Slug = slug;
        department.Description = request.Description.Trim();
        department.IsActive = request.IsActive;
        department.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/departments", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);
        return Ok(new DepartmentResponse(department.Id, department.Name, department.Slug, department.Description, department.IsActive));
    }

    [HttpGet("categories")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken) =>
        Ok(await dbContext.CourseCategories.AsNoTracking().OrderBy(item => item.Name)
            .Select(item => new CategoryResponse(item.Id, item.Name, item.Slug, item.Description, item.IsActive))
            .ToListAsync(cancellationToken));

    [HttpPost("categories")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> CreateCategory(CategoryRequest request, CancellationToken cancellationToken)
    {
        if (!SlugPattern.IsMatch(request.Slug)) return InvalidSlug();
        var name = request.Name.Trim();
        var slug = request.Slug.Trim();
        if (await dbContext.CourseCategories.AnyAsync(item => item.Name == name || item.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A category with this name or slug already exists." });

        var category = new CourseCategory { Id = Guid.NewGuid(), Name = name, Slug = slug, Description = request.Description.Trim() };
        dbContext.CourseCategories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/categories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);
        return Created($"/api/v1/admin/catalog/categories/{category.Id}", new CategoryResponse(category.Id, category.Name, category.Slug, category.Description, category.IsActive));
    }

    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> UpdateCategory(Guid id, CategoryRequest request, CancellationToken cancellationToken)
    {
        if (!SlugPattern.IsMatch(request.Slug)) return InvalidSlug();
        var category = await dbContext.CourseCategories.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category is null) return NotFound();
        var name = request.Name.Trim();
        var slug = request.Slug.Trim();
        if (await dbContext.CourseCategories.AnyAsync(item => item.Id != id && (item.Name == name || item.Slug == slug), cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A category with this name or slug already exists." });

        category.Name = name;
        category.Slug = slug;
        category.Description = request.Description.Trim();
        category.IsActive = request.IsActive;
        category.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/categories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);
        return Ok(new CategoryResponse(category.Id, category.Name, category.Slug, category.Description, category.IsActive));
    }

    [HttpGet("courses/{id:guid}")]
    public async Task<IActionResult> GetCourse(Guid id, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking()
            .Include(item => item.LearningObjectives)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        return Ok(new CourseRequest(course.Title, course.Slug, course.ShortDescription, course.FullDescription,
            course.ThumbnailUrl, course.PromotionalVideoUrl, course.DepartmentId, course.CategoryId,
            course.Difficulty, course.Language, course.DurationMinutes, course.Price, course.DiscountPrice,
            course.CertificateAvailable, course.LearningObjectives.OrderBy(item => item.Position)
                .Select(item => item.Description).ToArray()));
    }

    [HttpGet("courses")]
    public async Task<IActionResult> GetCourses([FromQuery] CourseStatus? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Page must be positive, page offsets must fit within supported limits, and pageSize must be between 1 and 100." });

        var query = dbContext.Courses.AsNoTracking();
        if (!User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(userId, out var instructorId)) return Forbid();
            query = query.Where(course => course.InstructorUserId == instructorId);
        }
        if (status.HasValue) query = query.Where(course => course.Status == status.Value);
        var totalCount = await query.CountAsync(cancellationToken);
        var courses = await query.OrderByDescending(course => course.UpdatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(course => new ManagedCourseResponse(course.Id, course.Title, course.Slug, course.Status.ToString(),
                course.Department.Name, course.Category.Name, course.InstructorUserId, course.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(new CatalogController.PagedResponse<ManagedCourseResponse>(courses, page, pageSize, totalCount));
    }

    [HttpPost("courses")]
    public async Task<IActionResult> CreateCourse(CourseRequest request, CancellationToken cancellationToken)
    {
        var validation = await ValidateCourseAsync(request, null, cancellationToken);
        if (validation is not null) return validation;
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        var now = DateTimeOffset.UtcNow;
        var course = new Course
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Slug = request.Slug.Trim(),
            ShortDescription = request.ShortDescription.Trim(),
            FullDescription = request.FullDescription.Trim(),
            ThumbnailUrl = NormalizeOptional(request.ThumbnailUrl),
            PromotionalVideoUrl = NormalizeOptional(request.PromotionalVideoUrl),
            DepartmentId = request.DepartmentId,
            CategoryId = request.CategoryId,
            InstructorUserId = User.IsInRole("Instructor") ? userId : null,
            Difficulty = request.Difficulty,
            Language = request.Language.Trim().ToLowerInvariant(),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price,
            DiscountPrice = request.DiscountPrice,
            CertificateAvailable = request.CertificateAvailable,
            Status = CourseStatus.Draft,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        ReplaceObjectives(course, request.LearningObjectives);
        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetCourse), new { id = course.Id },
            new CourseMutationResponse(course.Id, course.Slug, course.Status.ToString()));
    }

    [HttpPut("courses/{id:guid}")]
    public async Task<IActionResult> UpdateCourse(Guid id, CourseRequest request, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.Include(item => item.LearningObjectives)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();
        if (course.Status is CourseStatus.Published or CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Published and archived courses cannot be edited. Unpublish or restore the course first." });

        var validation = await ValidateCourseAsync(request, id, cancellationToken);
        if (validation is not null) return validation;
        course.Title = request.Title.Trim();
        course.Slug = request.Slug.Trim();
        course.ShortDescription = request.ShortDescription.Trim();
        course.FullDescription = request.FullDescription.Trim();
        course.ThumbnailUrl = NormalizeOptional(request.ThumbnailUrl);
        course.PromotionalVideoUrl = NormalizeOptional(request.PromotionalVideoUrl);
        course.DepartmentId = request.DepartmentId;
        course.CategoryId = request.CategoryId;
        course.Difficulty = request.Difficulty;
        course.Language = request.Language.Trim().ToLowerInvariant();
        course.DurationMinutes = request.DurationMinutes;
        course.Price = request.Price;
        course.DiscountPrice = request.DiscountPrice;
        course.CertificateAvailable = request.CertificateAvailable;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        ReplaceObjectives(course, request.LearningObjectives);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new CourseMutationResponse(course.Id, course.Slug, course.Status.ToString()));
    }

    [HttpPost("courses/{id:guid}/submit")]
    public async Task<IActionResult> SubmitForReview(Guid id, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();
        if (course.IsEditLocked || course.Status is CourseStatus.Published or CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Only draft or rejected courses can be submitted for review." });
        if (!await dbContext.CourseSections.AnyAsync(section => section.CourseId == id && section.Lessons.Any(), cancellationToken))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Add at least one section containing a lesson before submitting the course for review." });
        course.Status = CourseStatus.PendingReview;
        course.IsEditLocked = true;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new CourseMutationResponse(course.Id, course.Slug, course.Status.ToString()));
    }

    [HttpPost("courses/{id:guid}/review")]
    [Authorize(Policy = PermissionCatalog.CoursesReview)]
    public async Task<IActionResult> ReviewCourse(Guid id, ReviewCourseRequest request, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null) return NotFound();
        if (course.Status != CourseStatus.PendingReview)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Only courses pending review can be approved or rejected." });
        course.Status = request.Approved ? CourseStatus.Approved : CourseStatus.Rejected;
        course.IsEditLocked = request.Approved;
        if (!request.Approved) { course.EditLockedByUserId = null; course.EditLockedAtUtc = null; course.EditLockReason = null; }
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new CourseMutationResponse(course.Id, course.Slug, course.Status.ToString()));
    }

    [HttpPost("courses/{id:guid}/publish")]
    [Authorize(Policy = PermissionCatalog.CoursesReview)]
    public async Task<IActionResult> PublishCourse(Guid id, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null) return NotFound();
        if (course.Status != CourseStatus.Approved)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Only approved courses can be published." });
        course.Status = CourseStatus.Published;
        course.IsEditLocked = true;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new CourseMutationResponse(course.Id, course.Slug, course.Status.ToString()));
    }

    private async Task<IActionResult?> ValidateCourseAsync(CourseRequest request, Guid? excludingCourseId, CancellationToken cancellationToken)
    {
        if (!SlugPattern.IsMatch(request.Slug)) return InvalidSlug();
        var slug = request.Slug.Trim();
        if (await dbContext.Courses.AnyAsync(course => course.Slug == slug && course.Id != excludingCourseId, cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A course with this slug already exists." });
        if (!await dbContext.Departments.AnyAsync(item => item.Id == request.DepartmentId && item.IsActive, cancellationToken))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Select an active department." });
        if (!await dbContext.CourseCategories.AnyAsync(item => item.Id == request.CategoryId && item.IsActive, cancellationToken))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Select an active course category." });
        if (request.DiscountPrice.HasValue && request.DiscountPrice.Value >= request.Price)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Discount price must be lower than the course price." });
        if (!Enum.IsDefined(request.Difficulty))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Select a valid course difficulty." });
        if (request.LearningObjectives.Any(objective => string.IsNullOrWhiteSpace(objective) || objective.Trim().Length > 500))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Learning objectives must contain between 1 and 500 non-whitespace characters." });
        return null;
    }

    private bool CanManageCourse(Course course)
    {
        if (User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)) return true;
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId)
            && course.InstructorUserId == userId;
    }

    private static void ReplaceObjectives(Course course, IReadOnlyCollection<string> objectives)
    {
        course.LearningObjectives.Clear();
        var position = 0;
        foreach (var objective in objectives.Select(item => item.Trim()).Where(item => item.Length > 0))
        {
            course.LearningObjectives.Add(new CourseLearningObjective
            {
                Id = Guid.NewGuid(),
                CourseId = course.Id,
                Position = position++,
                Description = objective
            });
        }
    }

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private BadRequestObjectResult InvalidSlug() => BadRequest(new ProblemDetails
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Slugs must contain lowercase letters, numbers, and single hyphens between words."
    });

    public sealed record DepartmentRequest(
        [Required, StringLength(100, MinimumLength = 2)] string Name,
        [Required, StringLength(120, MinimumLength = 2)] string Slug,
        [StringLength(1000)] string Description,
        bool IsActive = true);

    public sealed record CategoryRequest(
        [Required, StringLength(100, MinimumLength = 2)] string Name,
        [Required, StringLength(120, MinimumLength = 2)] string Slug,
        [StringLength(1000)] string Description,
        bool IsActive = true);

    public sealed record CourseRequest(
        [Required, StringLength(180, MinimumLength = 5)] string Title,
        [Required, StringLength(180, MinimumLength = 2)] string Slug,
        [Required, StringLength(500, MinimumLength = 20)] string ShortDescription,
        [Required, StringLength(10000, MinimumLength = 30)] string FullDescription,
        [Url, StringLength(2048)] string? ThumbnailUrl,
        [Url, StringLength(2048)] string? PromotionalVideoUrl,
        [Required] Guid DepartmentId,
        [Required] Guid CategoryId,
        CourseDifficulty Difficulty,
        [Required, StringLength(10, MinimumLength = 2)] string Language,
        [Range(0, 100000)] int DurationMinutes,
        [Range(typeof(decimal), "0", "1000000")] decimal Price,
        [Range(typeof(decimal), "0", "1000000")] decimal? DiscountPrice,
        bool CertificateAvailable,
        [Required, MinLength(1), MaxLength(20)] IReadOnlyCollection<string> LearningObjectives);

    public sealed record ReviewCourseRequest(bool Approved);

    public sealed record DepartmentResponse(Guid Id, string Name, string Slug, string Description, bool IsActive);

    public sealed record CategoryResponse(Guid Id, string Name, string Slug, string Description, bool IsActive);

    public sealed record CourseMutationResponse(Guid Id, string Slug, string Status);

    public sealed record ManagedCourseResponse(Guid Id, string Title, string Slug, string Status,
        string Department, string Category, Guid? InstructorUserId, DateTimeOffset UpdatedAtUtc);
}
