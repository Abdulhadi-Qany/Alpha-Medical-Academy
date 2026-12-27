using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/categories")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class CategoryController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetCategories(
        [FromQuery] bool includeInactive = false,
        [FromQuery] Guid? parentId = null,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var query = dbContext.CourseCategories.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status == "active") query = query.Where(c => c.IsActive);
            else if (status == "inactive") query = query.Where(c => !c.IsActive);
        }
        else if (!includeInactive) query = query.Where(c => c.IsActive);
        if (parentId.HasValue) query = query.Where(c => c.ParentCategoryId == parentId.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(c => c.Name.Contains(search) || c.Slug.Contains(search) || (c.Description != null && c.Description.Contains(search)));

        var total = await query.CountAsync(cancellationToken);
        var categories = await query
            .Include(c => c.ParentCategory)
            .Include(c => c.ChildCategories)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CategoryDto(
                c.Id, c.Name, c.NameFa, c.NamePs, c.Slug, c.Description, c.DescriptionFa, c.DescriptionPs,
                c.ParentCategoryId, c.ParentCategory == null ? null : c.ParentCategory.Name,
                c.CategoryImageUrl, c.MetaTitle, c.MetaDescription, c.MetaKeywords,
                c.DisplayOrder, c.IsActive, c.IsDeleted,
                c.Courses.Count(crs => crs.Status == CourseStatus.Published), c.ChildCategories.Count,
                c.CreatedAtUtc, c.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<CategoryDto>(categories, page, pageSize, total));
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetCategoryTree(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CourseCategories.AsNoTracking()
            .Include(c => c.ChildCategories)
            .Where(c => c.ParentCategoryId == null && (includeInactive || c.IsActive));
        var roots = await query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken);

        var allCategories = await dbContext.CourseCategories.AsNoTracking()
            .Where(c => includeInactive || c.IsActive)
            .ToListAsync(cancellationToken);

        var lookup = allCategories.ToDictionary(c => c.Id);
        foreach (var category in allCategories)
        {
            category.ChildCategories = allCategories
                .Where(c => c.ParentCategoryId == category.Id)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToList();
        }

        return Ok(roots.Select(c => BuildCategoryTreeDto(c, lookup)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCategory(Guid id, CancellationToken cancellationToken)
    {
        var category = await dbContext.CourseCategories.AsNoTracking()
            .Include(c => c.ParentCategory)
            .Include(c => c.ChildCategories)
            .Include(c => c.Courses).ThenInclude(course => course.Department)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        var courseCount = category.Courses.Count(c => c.Status == CourseStatus.Published);

        Response.Headers.CacheControl = "no-store";
        return Ok(new CategoryDetailDto(
            category.Id, category.Name, category.NameFa, category.NamePs, category.Slug, category.Description,
            category.DescriptionFa, category.DescriptionPs,
            category.ParentCategoryId, category.ParentCategory?.Name,
            category.CategoryImageUrl, category.MetaTitle, category.MetaDescription,
            category.MetaKeywords, category.DisplayOrder, category.IsActive, category.IsDeleted,
            category.Courses.Select(course => new CategoryCourseSummary(course.Id, course.Title, course.Slug,
                course.Department?.Name ?? string.Empty, course.Status.ToString())).ToList(),
            category.ChildCategories.Select(child => new CategorySummary(child.Id, child.Name, child.NameFa, child.NamePs, child.Slug,
                child.Description, child.DisplayOrder, child.IsActive)).ToList(),
            courseCount, category.CreatedAtUtc, category.UpdatedAtUtc
        ));
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? GenerateSlug(request.Name) : request.Slug.ToLowerInvariant();
        if (await dbContext.CourseCategories.AnyAsync(c => c.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A category with this slug already exists" });

        if (request.ParentCategoryId.HasValue)
        {
            var parentExists = await dbContext.CourseCategories.AnyAsync(c => c.Id == request.ParentCategoryId.Value, cancellationToken);
            if (!parentExists) return NotFound(new ProblemDetails { Status = 404, Title = "Parent category not found" });

            var nameExists = await dbContext.CourseCategories.AnyAsync(c => c.ParentCategoryId == request.ParentCategoryId.Value && c.Name == request.Name.Trim(), cancellationToken);
            if (nameExists) return Conflict(new ProblemDetails { Status = 409, Title = "A category with this name already exists in this parent" });
        }
        else
        {
            var nameExists = await dbContext.CourseCategories.AnyAsync(c => c.ParentCategoryId == null && c.Name == request.Name.Trim(), cancellationToken);
            if (nameExists) return Conflict(new ProblemDetails { Status = 409, Title = "A root category with this name already exists" });
        }

        var category = new CourseCategory
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            NameFa = request.NameFa?.Trim() ?? string.Empty,
            NamePs = request.NamePs?.Trim() ?? string.Empty,
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            DescriptionFa = request.DescriptionFa?.Trim() ?? string.Empty,
            DescriptionPs = request.DescriptionPs?.Trim() ?? string.Empty,
            ParentCategoryId = request.ParentCategoryId,
            CategoryImageUrl = request.CategoryImageUrl,
            MetaTitle = request.MetaTitle,
            MetaDescription = request.MetaDescription,
            MetaKeywords = request.MetaKeywords,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseCategories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);

        await AuditAsync(category.Id, "CategoryCreated", "CourseCategory", category.Name, null,
            JsonSerializer.Serialize(new { category.Name, category.Slug, category.ParentCategoryId, category.IsActive }), userId, cancellationToken);

        return CreatedAtAction(nameof(GetCategory), new { id = category.Id },
            new CategoryDto(category.Id, category.Name, category.NameFa, category.NamePs, category.Slug, category.Description,
                category.DescriptionFa, category.DescriptionPs,
                category.ParentCategoryId, null, category.CategoryImageUrl,
                category.MetaTitle, category.MetaDescription, category.MetaKeywords,
                category.DisplayOrder, category.IsActive, category.IsDeleted, 0, 0,
                category.CreatedAtUtc, category.UpdatedAtUtc));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var category = await dbContext.CourseCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        var oldValues = new { category.Name, category.Slug, category.ParentCategoryId, category.IsActive, category.DisplayOrder, category.IsDeleted };

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != category.Slug)
        {
            if (await dbContext.CourseCategories.AnyAsync(c => c.Slug == request.Slug.ToLowerInvariant() && c.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A category with this slug already exists" });
            category.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null)
        {
            var newName = request.Name.Trim();
            var targetParentId = request.ParentCategoryId ?? category.ParentCategoryId;
            var nameExists = await dbContext.CourseCategories.AnyAsync(c => c.Id != id && c.ParentCategoryId == targetParentId && c.Name == newName, cancellationToken);
            if (nameExists)
            {
                var parentText = targetParentId.HasValue ? "in this parent" : "at root level";
                return Conflict(new ProblemDetails { Status = 409, Title = $"A category with this name already exists {parentText}" });
            }
            category.Name = newName;
        }
        if (request.NameFa != null) category.NameFa = request.NameFa.Trim();
        if (request.NamePs != null) category.NamePs = request.NamePs.Trim();
        if (request.Description != null) category.Description = request.Description.Trim();
        if (request.DescriptionFa != null) category.DescriptionFa = request.DescriptionFa.Trim();
        if (request.DescriptionPs != null) category.DescriptionPs = request.DescriptionPs.Trim();
        if (request.ParentCategoryId.HasValue)
        {
            if (request.ParentCategoryId.Value == id)
                return BadRequest(new ProblemDetails { Status = 400, Title = "A category cannot be its own parent" });
            var parentExists = await dbContext.CourseCategories.AnyAsync(c => c.Id == request.ParentCategoryId.Value, cancellationToken);
            if (!parentExists) return NotFound(new ProblemDetails { Status = 404, Title = "Parent category not found" });

            var nameExistsInNewParent = await dbContext.CourseCategories.AnyAsync(c => c.Id != id && c.ParentCategoryId == request.ParentCategoryId.Value && c.Name == category.Name, cancellationToken);
            if (nameExistsInNewParent)
                return Conflict(new ProblemDetails { Status = 409, Title = "A category with this name already exists in the new parent" });

            category.ParentCategoryId = request.ParentCategoryId.Value;
        }
        if (request.CategoryImageUrl != null) category.CategoryImageUrl = request.CategoryImageUrl;
        if (request.MetaTitle != null) category.MetaTitle = request.MetaTitle;
        if (request.MetaDescription != null) category.MetaDescription = request.MetaDescription;
        if (request.MetaKeywords != null) category.MetaKeywords = request.MetaKeywords;
        if (request.DisplayOrder.HasValue) category.DisplayOrder = request.DisplayOrder.Value;
        if (request.IsActive.HasValue) category.IsActive = request.IsActive.Value;
        category.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        var newValues = new { category.Name, category.Slug, category.ParentCategoryId, category.IsActive, category.DisplayOrder, category.IsDeleted };
        await AuditAsync(category.Id, "CategoryUpdated", "CourseCategory", category.Name,
            JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(newValues), userId, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, [FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var category = await dbContext.CourseCategories
            .Include(c => c.Courses)
            .Include(c => c.ChildCategories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        if (!force && (category.Courses.Any() || category.ChildCategories.Any()))
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Cannot delete a category that has courses or child categories.",
                Detail = $"This category has {category.Courses.Count} course(s) and {category.ChildCategories.Count} child category(ies). Use force=true to soft-delete instead."
            });

        if (force)
        {
            category.IsDeleted = true;
            category.DeletedAtUtc = DateTimeOffset.UtcNow;
            category.IsActive = false;
            category.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await AuditAsync(category.Id, "CategorySoftDeleted", "CourseCategory", category.Name,
                null, JsonSerializer.Serialize(new { category.IsDeleted }), userId, cancellationToken);
            return NoContent();
        }

        dbContext.CourseCategories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(category.Id, "CategoryDeleted", "CourseCategory", category.Name,
            JsonSerializer.Serialize(new { category.Name, category.Slug }), null, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> ArchiveCategory(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var category = await dbContext.CourseCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        category.IsActive = false;
        category.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(category.Id, "CategoryArchived", "CourseCategory", category.Name,
            null, JsonSerializer.Serialize(new { category.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateCategory(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var category = await dbContext.CourseCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        category.IsActive = true;
        category.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(category.Id, "CategoryActivated", "CourseCategory", category.Name,
            null, JsonSerializer.Serialize(new { category.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/merge")]
    public async Task<IActionResult> MergeCategory(Guid id, MergeCategoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var source = await dbContext.CourseCategories
            .Include(c => c.Courses)
            .Include(c => c.ChildCategories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (source is null) return NotFound(new ProblemDetails { Status = 404, Title = "Source category not found" });

        var target = await dbContext.CourseCategories.FirstOrDefaultAsync(c => c.Id == request.TargetCategoryId, cancellationToken);
        if (target is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target category not found" });
        if (source.Id == target.Id) return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot merge a category into itself" });
        if (await IsDescendantAsync(target, source, cancellationToken)) return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot merge a category into its own descendant" });

        var courseCount = source.Courses.Count;
        foreach (var course in source.Courses)
        {
            course.CategoryId = target.Id;
        }

        foreach (var child in source.ChildCategories)
        {
            child.ParentCategoryId = target.Id;
        }

        source.IsDeleted = true;
        source.DeletedAtUtc = DateTimeOffset.UtcNow;
        source.IsActive = false;
        source.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var mergeRecord = new TaxonomyMergeRecord
        {
            Id = Guid.NewGuid(),
            EntityType = "CourseCategory",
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

        await AuditAsync(source.Id, "CategoryMerged", "CourseCategory", source.Name,
            JsonSerializer.Serialize(new { source.Id, source.Name, courseCount }),
            JsonSerializer.Serialize(new { target.Id, target.Name }), userId, cancellationToken);

        return Ok(new { message = $"Category '{source.Name}' merged into '{target.Name}'. {courseCount} course(s) and {source.ChildCategories.Count} child category(ies) reassigned." });
    }

    private async Task<bool> IsDescendantAsync(CourseCategory potentialDescendant, CourseCategory ancestor, CancellationToken cancellationToken)
    {
        var current = potentialDescendant.ParentCategoryId;
        while (current.HasValue)
        {
            if (current.Value == ancestor.Id) return true;
            var parent = await dbContext.CourseCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == current.Value, cancellationToken);
            if (parent is null) break;
            current = parent.ParentCategoryId;
        }
        return false;
    }

    [HttpGet("{id:guid}/usage")]
    public async Task<IActionResult> GetCategoryUsage(Guid id, CancellationToken cancellationToken)
    {
        var category = await dbContext.CourseCategories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        var courseCount = await dbContext.Courses.CountAsync(c => c.CategoryId == id, cancellationToken);
        var publishedCount = await dbContext.Courses.CountAsync(c => c.CategoryId == id && c.Status == CourseStatus.Published, cancellationToken);
        var childCount = await dbContext.CourseCategories.CountAsync(c => c.ParentCategoryId == id, cancellationToken);
        var activeChildCount = await dbContext.CourseCategories.CountAsync(c => c.ParentCategoryId == id && c.IsActive, cancellationToken);

        return Ok(new CategoryUsageDto(
            category.Id, category.Name, courseCount, publishedCount,
            childCount, activeChildCount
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
            .Where(a => a.EntityType == "CourseCategory");
        if (entityId.HasValue) query = query.Where(a => a.EntityId == entityId.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<TaxonomyAudit>(items, page, pageSize, total));
    }

    private CategoryTreeDto BuildCategoryTreeDto(CourseCategory category, Dictionary<Guid, CourseCategory> lookup)
    {
        var children = lookup.Values
            .Where(c => c.ParentCategoryId == category.Id)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => BuildCategoryTreeDto(c, lookup))
            .ToList();

        return new CategoryTreeDto(
            category.Id, category.Name, category.NameFa, category.NamePs, category.Slug,
            category.Description, category.DescriptionFa, category.DescriptionPs,
            category.CategoryImageUrl, category.MetaTitle, category.MetaDescription, category.MetaKeywords,
            category.DisplayOrder, category.IsActive, children,
            category.Courses.Count(c => c.Status == CourseStatus.Published), children.Count
        );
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

    public sealed record CategoryDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid? ParentCategoryId, string? ParentCategoryName,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder, bool IsActive, bool IsDeleted,
        int CourseCount, int ChildCount,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CategoryTreeDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder, bool IsActive,
        IReadOnlyCollection<CategoryTreeDto> Children,
        int CourseCount, int ChildCount);

    public sealed record CategoryDetailDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug, string Description,
        string DescriptionFa, string DescriptionPs,
        Guid? ParentCategoryId, string? ParentCategoryName,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder, bool IsActive, bool IsDeleted,
        IReadOnlyCollection<CategoryCourseSummary> Courses,
        IReadOnlyCollection<CategorySummary> ChildCategories,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CategoryCourseSummary(Guid Id, string Title, string Slug, string Department, string Status);
    public sealed record CategorySummary(Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, int DisplayOrder, bool IsActive);

    public sealed record CategoryUsageDto(
        Guid Id, string Name, int CourseCount, int PublishedCourseCount,
        int ChildCount, int ActiveChildCount);

    public sealed record CreateCategoryRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        Guid? ParentCategoryId,
        string? CategoryImageUrl,
        [StringLength(200)] string? MetaTitle,
        [StringLength(500)] string? MetaDescription,
        [StringLength(500)] string? MetaKeywords,
        int DisplayOrder = 0,
        bool IsActive = true);

    public sealed record UpdateCategoryRequest(
        [StringLength(100)] string? Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        Guid? ParentCategoryId,
        string? CategoryImageUrl,
        [StringLength(200)] string? MetaTitle,
        [StringLength(500)] string? MetaDescription,
        [StringLength(500)] string? MetaKeywords,
        int? DisplayOrder,
        bool? IsActive);

    public sealed record MergeCategoryRequest([Required] Guid TargetCategoryId);
}