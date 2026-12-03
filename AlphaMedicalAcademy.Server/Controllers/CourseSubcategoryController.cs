using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/subcategories")]
[Authorize(Roles = "SuperAdministrator,Administrator,AcademicManager")]
public sealed class CourseSubcategoryController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ICacheInvalidationService cacheInvalidation) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetSubcategories(
        [FromQuery] bool includeInactive = false,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var query = dbContext.CourseSubcategories.AsNoTracking();
        if (!includeInactive) query = query.Where(s => s.IsActive);
        if (categoryId.HasValue) query = query.Where(s => s.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(s => s.Name.Contains(search) || s.Slug.Contains(search));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(s => s.DisplayOrder).ThenBy(s => s.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(s => new CourseSubcategoryDto(
                s.Id, s.Name, s.NameFa, s.NamePs, s.Slug, s.Description, s.DescriptionFa, s.DescriptionPs,
                s.CategoryId, s.Category.Name,
                s.IsActive, s.IsDeleted, s.DisplayOrder,
                s.Courses.Count(c => c.Status == CourseStatus.Published),
                s.CreatedAtUtc, s.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<CourseSubcategoryDto>(items, page, pageSize, total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSubcategory(Guid id, CancellationToken cancellationToken)
    {
        var sub = await dbContext.CourseSubcategories.AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Courses)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sub is null) return NotFound(new ProblemDetails { Status = 404, Title = "Subcategory not found" });

        var courseCount = sub.Courses.Count(c => c.Status == CourseStatus.Published);

        Response.Headers.CacheControl = "no-store";
        return Ok(new CourseSubcategoryDetailDto(
            sub.Id, sub.Name, sub.NameFa, sub.NamePs, sub.Slug,
            sub.Description, sub.DescriptionFa, sub.DescriptionPs,
            sub.CategoryId, sub.Category.Name,
            sub.IsActive, sub.IsDeleted, sub.DisplayOrder,
            sub.Courses.Select(c => new CourseSubcategoryCourseSummary(c.Id, c.Title, c.Slug, c.Status.ToString())).ToList(),
            courseCount,
            sub.CreatedAtUtc, sub.UpdatedAtUtc
        ));
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubcategory(CreateSubcategoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var category = await dbContext.CourseCategories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Parent category not found" });

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? GenerateSlug(request.Name) : request.Slug.ToLowerInvariant();
        if (await dbContext.CourseSubcategories.AnyAsync(s => s.CategoryId == request.CategoryId && s.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A subcategory with this slug already exists in this category" });

        var nameExists = await dbContext.CourseSubcategories.AnyAsync(s => s.CategoryId == request.CategoryId && s.Name == request.Name.Trim(), cancellationToken);
        if (nameExists) return Conflict(new ProblemDetails { Status = 409, Title = "A subcategory with this name already exists in this category" });

        var sub = new CourseSubcategory
        {
            Id = Guid.NewGuid(),
            CategoryId = request.CategoryId,
            Name = request.Name.Trim(),
            NameFa = request.NameFa?.Trim() ?? string.Empty,
            NamePs = request.NamePs?.Trim() ?? string.Empty,
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            DescriptionFa = request.DescriptionFa?.Trim() ?? string.Empty,
            DescriptionPs = request.DescriptionPs?.Trim() ?? string.Empty,
            IsActive = request.IsActive,
            DisplayOrder = request.DisplayOrder,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseSubcategories.Add(sub);
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(sub.Id, "SubcategoryCreated", "CourseSubcategory", sub.Name, null,
            JsonSerializer.Serialize(new { sub.Name, sub.Slug, sub.CategoryId, sub.IsActive }), userId, cancellationToken);

        return CreatedAtAction(nameof(GetSubcategory), new { id = sub.Id }, new CourseSubcategoryDto(
            sub.Id, sub.Name, sub.NameFa, sub.NamePs, sub.Slug,
            sub.Description, sub.DescriptionFa, sub.DescriptionPs,
            sub.CategoryId, category.Name,
            sub.IsActive, sub.IsDeleted, sub.DisplayOrder, 0,
            sub.CreatedAtUtc, sub.UpdatedAtUtc
        ));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateSubcategory(Guid id, UpdateSubcategoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var sub = await dbContext.CourseSubcategories
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sub is null) return NotFound(new ProblemDetails { Status = 404, Title = "Subcategory not found" });

        var oldValues = new { sub.Name, sub.Slug, sub.IsActive, sub.DisplayOrder, sub.IsDeleted };

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != sub.Slug)
        {
            if (await dbContext.CourseSubcategories.AnyAsync(s => s.CategoryId == sub.CategoryId && s.Slug == request.Slug.ToLowerInvariant() && s.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A subcategory with this slug already exists in this category" });
            sub.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null)
        {
            var newName = request.Name.Trim();
            var nameExists = await dbContext.CourseSubcategories.AnyAsync(s => s.CategoryId == sub.CategoryId && s.Id != id && s.Name == newName, cancellationToken);
            if (nameExists)
                return Conflict(new ProblemDetails { Status = 409, Title = "A subcategory with this name already exists in this category" });
            sub.Name = newName;
        }
        if (request.NameFa != null) sub.NameFa = request.NameFa.Trim();
        if (request.NamePs != null) sub.NamePs = request.NamePs.Trim();
        if (request.Description != null) sub.Description = request.Description.Trim();
        if (request.DescriptionFa != null) sub.DescriptionFa = request.DescriptionFa.Trim();
        if (request.DescriptionPs != null) sub.DescriptionPs = request.DescriptionPs.Trim();
        if (request.IsActive.HasValue) sub.IsActive = request.IsActive.Value;
        if (request.DisplayOrder.HasValue) sub.DisplayOrder = request.DisplayOrder.Value;
        sub.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        var newValues = new { sub.Name, sub.Slug, sub.IsActive, sub.DisplayOrder, sub.IsDeleted };
        await AuditAsync(sub.Id, "SubcategoryUpdated", "CourseSubcategory", sub.Name,
            JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(newValues), userId, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSubcategory(Guid id, [FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var sub = await dbContext.CourseSubcategories
            .Include(s => s.Courses)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sub is null) return NotFound(new ProblemDetails { Status = 404, Title = "Subcategory not found" });

        if (!force && sub.Courses.Any())
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Cannot delete a subcategory that has courses. Archive it instead.",
                Detail = $"This subcategory has {sub.Courses.Count} course(s). Use force=true to soft-delete instead."
            });

        if (force)
        {
            sub.IsDeleted = true;
            sub.DeletedAtUtc = DateTimeOffset.UtcNow;
            sub.IsActive = false;
            sub.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);

            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

            await AuditAsync(sub.Id, "SubcategorySoftDeleted", "CourseSubcategory", sub.Name,
                null, JsonSerializer.Serialize(new { sub.IsDeleted }), userId, cancellationToken);
            return NoContent();
        }

        dbContext.CourseSubcategories.Remove(sub);
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(sub.Id, "SubcategoryDeleted", "CourseSubcategory", sub.Name,
            JsonSerializer.Serialize(new { sub.Name, sub.Slug }), null, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> ArchiveSubcategory(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var sub = await dbContext.CourseSubcategories.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sub is null) return NotFound(new ProblemDetails { Status = 404, Title = "Subcategory not found" });

        sub.IsActive = false;
        sub.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(sub.Id, "SubcategoryArchived", "CourseSubcategory", sub.Name,
            null, JsonSerializer.Serialize(new { sub.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateSubcategory(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var sub = await dbContext.CourseSubcategories.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sub is null) return NotFound(new ProblemDetails { Status = 404, Title = "Subcategory not found" });

        sub.IsActive = true;
        sub.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(sub.Id, "SubcategoryActivated", "CourseSubcategory", sub.Name,
            null, JsonSerializer.Serialize(new { sub.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/merge")]
    public async Task<IActionResult> MergeSubcategory(Guid id, MergeSubcategoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var source = await dbContext.CourseSubcategories
            .Include(s => s.Courses)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (source is null) return NotFound(new ProblemDetails { Status = 404, Title = "Source subcategory not found" });

        var target = await dbContext.CourseSubcategories.FirstOrDefaultAsync(s => s.Id == request.TargetSubcategoryId, cancellationToken);
        if (target is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target subcategory not found" });
        if (source.Id == target.Id) return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot merge a subcategory into itself" });
        if (source.CategoryId != target.CategoryId) return BadRequest(new ProblemDetails { Status = 400, Title = "Both subcategories must belong to the same category" });

        var courseCount = source.Courses.Count;
        foreach (var course in source.Courses)
        {
            course.SubcategoryId = target.Id;
        }

        source.IsDeleted = true;
        source.DeletedAtUtc = DateTimeOffset.UtcNow;
        source.IsActive = false;
        source.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var mergeRecord = new TaxonomyMergeRecord
        {
            Id = Guid.NewGuid(),
            EntityType = "CourseSubcategory",
            SourceEntityId = source.Id,
            SourceEntityName = source.Name,
            TargetEntityId = target.Id,
            TargetEntityName = target.Name,
            AffectedCourseCount = courseCount,
            MergedByUserId = userId,
            MergedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.TaxonomyMergeRecords.Add(mergeRecord);

        await dbContext.SaveChangesAsync(cancellationToken);

        await AuditAsync(source.Id, "SubcategoryMerged", "CourseSubcategory", source.Name,
            JsonSerializer.Serialize(new { source.Id, source.Name, courseCount }),
            JsonSerializer.Serialize(new { target.Id, target.Name }), userId, cancellationToken);

        return Ok(new { message = $"Subcategory '{source.Name}' merged into '{target.Name}'. {courseCount} course(s) reassigned." });
    }

    [HttpGet("{id:guid}/usage")]
    public async Task<IActionResult> GetSubcategoryUsage(Guid id, CancellationToken cancellationToken)
    {
        var sub = await dbContext.CourseSubcategories.AsNoTracking()
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sub is null) return NotFound(new ProblemDetails { Status = 404, Title = "Subcategory not found" });

        var courseCount = await dbContext.Courses.CountAsync(c => c.SubcategoryId == id, cancellationToken);
        var publishedCount = await dbContext.Courses.CountAsync(c => c.SubcategoryId == id && c.Status == CourseStatus.Published, cancellationToken);

        return Ok(new CourseSubcategoryUsageDto(
            sub.Id, sub.Name, sub.Category.Name, courseCount, publishedCount
        ));
    }

    [HttpGet("audit")]
    public async Task<IActionResult> GetAuditLog(
        [FromQuery] Guid? entityId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var query = dbContext.TaxonomyAudits.AsNoTracking()
            .Where(a => a.EntityType == "CourseSubcategory");
        if (entityId.HasValue) query = query.Where(a => a.EntityId == entityId.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<TaxonomyAudit>(items, page, pageSize, total));
    }

    private async Task AuditAsync(Guid entityId, string action, string entityType, string entityName,
        string? oldValueJson, string? newValueJson, Guid userId, CancellationToken cancellationToken)
    {
        var actor = await userManager.FindByIdAsync(userId.ToString());
        var audit = new TaxonomyAudit
        {
            Id = Guid.NewGuid(),
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            OldValueJson = oldValueJson,
            NewValueJson = newValueJson,
            ChangedByUserId = userId,
            ChangedByUserName = (await userManager.FindByIdAsync(userId.ToString())) != null
                ? $"{actor.FirstName} {actor.LastName}" : "Unknown",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(Request.Headers.UserAgent.ToString().Length, 512)]
        };
        dbContext.TaxonomyAudits.Add(audit);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string GenerateSlug(string name) =>
        name.ToLowerInvariant().Trim().Replace(" ", "-").Replace("&", "and");

    public sealed record PagedResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);

    public sealed record CourseSubcategoryDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid CategoryId, string CategoryName,
        bool IsActive, bool IsDeleted, int DisplayOrder,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CourseSubcategoryDetailDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid CategoryId, string CategoryName,
        bool IsActive, bool IsDeleted, int DisplayOrder,
        IReadOnlyCollection<CourseSubcategoryCourseSummary> Courses,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CourseSubcategoryCourseSummary(Guid Id, string Title, string Slug, string Status);

    public sealed record CourseSubcategoryUsageDto(
        Guid Id, string Name, string CategoryName, int CourseCount, int PublishedCourseCount);

    public sealed record CreateSubcategoryRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [Required] Guid CategoryId,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        bool IsActive = true,
        int DisplayOrder = 0);

    public sealed record UpdateSubcategoryRequest(
        [StringLength(100)] string? Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        bool? IsActive,
        int? DisplayOrder);

    public sealed record MergeSubcategoryRequest([Required] Guid TargetSubcategoryId);
}