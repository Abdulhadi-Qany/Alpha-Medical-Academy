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
[Authorize(Roles = "SuperAdministrator,Administrator,AcademicManager")]
public sealed class CategoryController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await dbContext.CourseCategories.AsNoTracking()
            .Include(c => c.ParentCategory)
            .Include(c => c.ChildCategories)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryDto(
                c.Id, c.Name, c.Slug, c.Description, c.ParentCategoryId,
                c.ParentCategory == null ? null : c.ParentCategory.Name, c.CategoryImageUrl,
                c.MetaTitle, c.MetaDescription, c.MetaKeywords,
                c.DisplayOrder, c.IsActive,
                c.Courses.Count, c.ChildCategories.Count,
                c.CreatedAtUtc, c.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(categories);
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetCategoryTree(CancellationToken cancellationToken)
    {
        var categories = await dbContext.CourseCategories.AsNoTracking()
            .Include(c => c.ChildCategories)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var lookup = categories.ToDictionary(c => c.Id);
        var roots = categories.Where(c => c.ParentCategoryId == null).ToList();

        foreach (var category in categories)
        {
            category.ChildCategories = categories
                .Where(c => c.ParentCategoryId == category.Id)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToList();
        }

        return Ok(roots.Select(c => new CategoryTreeDto(
            c.Id, c.Name, c.Slug, c.Description, c.CategoryImageUrl,
            c.MetaTitle, c.MetaDescription, c.MetaKeywords,
            c.DisplayOrder, c.IsActive,
            c.ChildCategories.Select(child => new CategoryTreeDto(
                child.Id, child.Name, child.Slug, child.Description, child.CategoryImageUrl,
                child.MetaTitle, child.MetaDescription, child.MetaKeywords,
                child.DisplayOrder, child.IsActive,
                Array.Empty<CategoryTreeDto>(),
                0, 0
            )).ToList(),
            0, 0
        )));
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
        Response.Headers.CacheControl = "no-store";
        return Ok(new CategoryDetailDto(
            category.Id, category.Name, category.Slug, category.Description,
            category.ParentCategoryId, category.ParentCategory?.Name,
            category.CategoryImageUrl, category.MetaTitle, category.MetaDescription,
            category.MetaKeywords, category.DisplayOrder, category.IsActive,
            category.Courses.Select(course => new CategoryCourseSummary(course.Id, course.Title, course.Slug,
                course.Department?.Name ?? string.Empty, course.Status.ToString())).ToList(),
            category.ChildCategories.Select(child => new CategorySummary(child.Id, child.Name, child.Slug,
                child.Description, child.DisplayOrder, child.IsActive)).ToList(),
            category.CreatedAtUtc, category.UpdatedAtUtc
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
        }

        var category = new CourseCategory
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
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
        return CreatedAtAction(nameof(GetCategory), new { id = category.Id },
            new CategoryDto(category.Id, category.Name, category.Slug, category.Description,
                category.ParentCategoryId, null, category.CategoryImageUrl,
                category.MetaTitle, category.MetaDescription, category.MetaKeywords,
                category.DisplayOrder, category.IsActive, 0, 0,
                category.CreatedAtUtc, category.UpdatedAtUtc));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var category = await dbContext.CourseCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != category.Slug)
        {
            if (await dbContext.CourseCategories.AnyAsync(c => c.Slug == request.Slug.ToLowerInvariant() && c.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A category with this slug already exists" });
            category.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null) category.Name = request.Name.Trim();
        if (request.Description != null) category.Description = request.Description.Trim();
        if (request.ParentCategoryId.HasValue)
        {
            if (request.ParentCategoryId.Value == id)
                return BadRequest(new ProblemDetails { Status = 400, Title = "A category cannot be its own parent" });
            var parentExists = await dbContext.CourseCategories.AnyAsync(c => c.Id == request.ParentCategoryId.Value, cancellationToken);
            if (!parentExists) return NotFound(new ProblemDetails { Status = 404, Title = "Parent category not found" });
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
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var category = await dbContext.CourseCategories
            .Include(c => c.Courses)
            .Include(c => c.ChildCategories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found" });

        if (category.Courses.Any())
            return Conflict(new ProblemDetails { Status = 409, Title = "Cannot delete a category that has courses. Archive it instead." });
        if (category.ChildCategories.Any())
            return Conflict(new ProblemDetails { Status = 409, Title = "Cannot delete a category that has child categories." });

        dbContext.CourseCategories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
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
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string GenerateSlug(string name) =>
        name.ToLowerInvariant().Trim().Replace(" ", "-").Replace("&", "and");

    public sealed record CategoryDto(
        Guid Id, string Name, string Slug, string Description,
        Guid? ParentCategoryId, string? ParentCategoryName,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder, bool IsActive,
        int CourseCount, int ChildCount,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CategoryTreeDto(
        Guid Id, string Name, string Slug, string Description,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder, bool IsActive,
        IReadOnlyCollection<CategoryTreeDto> Children,
        int CourseCount, int ChildCount);

    public sealed record CategoryDetailDto(
        Guid Id, string Name, string Slug, string Description,
        Guid? ParentCategoryId, string? ParentCategoryName,
        string? CategoryImageUrl, string? MetaTitle, string? MetaDescription, string? MetaKeywords,
        int DisplayOrder, bool IsActive,
        IReadOnlyCollection<CategoryCourseSummary> Courses,
        IReadOnlyCollection<CategorySummary> ChildCategories,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CategoryCourseSummary(Guid Id, string Title, string Slug, string Department, string Status);
    public sealed record CategorySummary(Guid Id, string Name, string Slug, string Description, int DisplayOrder, bool IsActive);

    public sealed record CreateCategoryRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        Guid? ParentCategoryId,
        string? CategoryImageUrl,
        [StringLength(200)] string? MetaTitle,
        [StringLength(500)] string? MetaDescription,
        [StringLength(500)] string? MetaKeywords,
        int DisplayOrder = 0,
        bool IsActive = true);

    public sealed record UpdateCategoryRequest(
        [StringLength(100)] string? Name,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        Guid? ParentCategoryId,
        string? CategoryImageUrl,
        [StringLength(200)] string? MetaTitle,
        [StringLength(500)] string? MetaDescription,
        [StringLength(500)] string? MetaKeywords,
        int? DisplayOrder,
        bool? IsActive);
}