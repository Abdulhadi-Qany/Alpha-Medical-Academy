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
[Route("api/v1/admin/course-types")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class CourseTypeEntityController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ICacheInvalidationService cacheInvalidation) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetCourseTypes(
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var query = dbContext.CourseTypes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status == "active") query = query.Where(t => t.IsActive);
            else if (status == "inactive") query = query.Where(t => !t.IsActive);
        }
        else if (!includeInactive) query = query.Where(t => t.IsActive);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(t => t.Name.Contains(search) || t.Slug.Contains(search) || (t.Description != null && t.Description.Contains(search)));

        var total = await query.CountAsync(cancellationToken);
        var types = await query
            .OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new CourseTypeEntityDto(
                t.Id, t.Name, t.NameFa, t.NamePs, t.Slug, t.Description, t.DescriptionFa, t.DescriptionPs,
                t.IsActive, t.IsDeleted, t.DisplayOrder,
                t.Courses.Count(c => c.Status == CourseStatus.Published),
                t.CreatedAtUtc, t.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<CourseTypeEntityDto>(types, page, pageSize, total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCourseType(Guid id, CancellationToken cancellationToken)
    {
        var type = await dbContext.CourseTypes.AsNoTracking()
            .Include(t => t.Courses)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (type is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course type not found" });

        var courseCount = type.Courses.Count(c => c.Status == CourseStatus.Published);

        Response.Headers.CacheControl = "no-store";
        return Ok(new CourseTypeEntityDetailDto(
            type.Id, type.Name, type.NameFa, type.NamePs, type.Slug,
            type.Description, type.DescriptionFa, type.DescriptionPs,
            type.IsActive, type.IsDeleted, type.DisplayOrder,
            type.Courses.Select(c => new CourseTypeEntityCourseSummary(c.Id, c.Title, c.Slug, c.Status.ToString())).ToList(),
            courseCount,
            type.CreatedAtUtc, type.UpdatedAtUtc
        ));
    }

    [HttpPost]
    public async Task<IActionResult> CreateCourseType(CreateCourseTypeEntityRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? GenerateSlug(request.Name) : request.Slug.ToLowerInvariant();
        if (await dbContext.CourseTypes.AnyAsync(t => t.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A course type with this slug already exists" });

        var type = new CourseTypeEntity
        {
            Id = Guid.NewGuid(),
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

        dbContext.CourseTypes.Add(type);
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/course-types", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(type.Id, "CourseTypeCreated", "CourseTypeEntity", type.Name, null,
            JsonSerializer.Serialize(new { type.Name, type.Slug, type.IsActive }), userId, cancellationToken);

        return CreatedAtAction(nameof(GetCourseType), new { id = type.Id }, new CourseTypeEntityDto(
            type.Id, type.Name, type.NameFa, type.NamePs, type.Slug,
            type.Description, type.DescriptionFa, type.DescriptionPs,
            type.IsActive, type.IsDeleted, type.DisplayOrder, 0,
            type.CreatedAtUtc, type.UpdatedAtUtc
        ));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCourseType(Guid id, UpdateCourseTypeEntityRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var type = await dbContext.CourseTypes.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (type is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course type not found" });

        var oldValues = new { type.Name, type.Slug, type.IsActive, type.DisplayOrder, type.IsDeleted };

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != type.Slug)
        {
            if (await dbContext.CourseTypes.AnyAsync(t => t.Slug == request.Slug.ToLowerInvariant() && t.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A course type with this slug already exists" });
            type.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null) type.Name = request.Name.Trim();
        if (request.NameFa != null) type.NameFa = request.NameFa.Trim();
        if (request.NamePs != null) type.NamePs = request.NamePs.Trim();
        if (request.Description != null) type.Description = request.Description.Trim();
        if (request.DescriptionFa != null) type.DescriptionFa = request.DescriptionFa.Trim();
        if (request.DescriptionPs != null) type.DescriptionPs = request.DescriptionPs.Trim();
        if (request.IsActive.HasValue) type.IsActive = request.IsActive.Value;
        if (request.DisplayOrder.HasValue) type.DisplayOrder = request.DisplayOrder.Value;
        type.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/course-types", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        var newValues = new { type.Name, type.Slug, type.IsActive, type.DisplayOrder, type.IsDeleted };
        await AuditAsync(type.Id, "CourseTypeUpdated", "CourseTypeEntity", type.Name,
            JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(newValues), userId, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCourseType(Guid id, [FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var type = await dbContext.CourseTypes
            .Include(t => t.Courses)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (type is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course type not found" });

        if (!force && type.Courses.Any())
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Cannot delete a course type that has courses. Archive it instead.",
                Detail = $"This course type has {type.Courses.Count} course(s). Use force=true to soft-delete instead."
            });

        if (force)
        {
            type.IsDeleted = true;
            type.DeletedAtUtc = DateTimeOffset.UtcNow;
            type.IsActive = false;
            type.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);

            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/course-types", cancellationToken);
            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

            await AuditAsync(type.Id, "CourseTypeSoftDeleted", "CourseTypeEntity", type.Name,
                null, JsonSerializer.Serialize(new { type.IsDeleted }), userId, cancellationToken);
            return NoContent();
        }

        dbContext.CourseTypes.Remove(type);
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/course-types", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(type.Id, "CourseTypeDeleted", "CourseTypeEntity", type.Name,
            JsonSerializer.Serialize(new { type.Name, type.Slug }), null, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> ArchiveCourseType(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var type = await dbContext.CourseTypes.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (type is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course type not found" });

        type.IsActive = false;
        type.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/course-types", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(type.Id, "CourseTypeArchived", "CourseTypeEntity", type.Name,
            null, JsonSerializer.Serialize(new { type.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateCourseType(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var type = await dbContext.CourseTypes.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (type is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course type not found" });

        type.IsActive = true;
        type.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/course-types", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(type.Id, "CourseTypeActivated", "CourseTypeEntity", type.Name,
            null, JsonSerializer.Serialize(new { type.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/merge")]
    public async Task<IActionResult> MergeCourseType(Guid id, MergeCourseTypeEntityRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var source = await dbContext.CourseTypes
            .Include(t => t.Courses)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (source is null) return NotFound(new ProblemDetails { Status = 404, Title = "Source course type not found" });

        var target = await dbContext.CourseTypes.FirstOrDefaultAsync(t => t.Id == request.TargetCourseTypeId, cancellationToken);
        if (target is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target course type not found" });
        if (source.Id == target.Id) return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot merge a course type into itself" });

        var courseCount = source.Courses.Count;
        foreach (var course in source.Courses)
        {
            course.CourseTypeEntityId = target.Id;
        }

        source.IsDeleted = true;
        source.DeletedAtUtc = DateTimeOffset.UtcNow;
        source.IsActive = false;
        source.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var mergeRecord = new TaxonomyMergeRecord
        {
            Id = Guid.NewGuid(),
            EntityType = "CourseTypeEntity",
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

        await AuditAsync(source.Id, "CourseTypeMerged", "CourseTypeEntity", source.Name,
            JsonSerializer.Serialize(new { source.Id, source.Name, courseCount }),
            JsonSerializer.Serialize(new { target.Id, target.Name }), userId, cancellationToken);

        return Ok(new { message = $"Course type '{source.Name}' merged into '{target.Name}'. {courseCount} course(s) reassigned." });
    }

    [HttpGet("{id:guid}/usage")]
    public async Task<IActionResult> GetCourseTypeUsage(Guid id, CancellationToken cancellationToken)
    {
        var type = await dbContext.CourseTypes.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (type is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course type not found" });

        var courseCount = await dbContext.Courses.CountAsync(c => c.CourseTypeEntityId == id, cancellationToken);
        var publishedCount = await dbContext.Courses.CountAsync(c => c.CourseTypeEntityId == id && c.Status == CourseStatus.Published, cancellationToken);

        return Ok(new CourseTypeEntityUsageDto(
            type.Id, type.Name, courseCount, publishedCount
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
            .Where(a => a.EntityType == "CourseTypeEntity");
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

    public sealed record CourseTypeEntityDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        bool IsActive, bool IsDeleted, int DisplayOrder,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CourseTypeEntityDetailDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        bool IsActive, bool IsDeleted, int DisplayOrder,
        IReadOnlyCollection<CourseTypeEntityCourseSummary> Courses,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CourseTypeEntityCourseSummary(Guid Id, string Title, string Slug, string Status);

    public sealed record CourseTypeEntityUsageDto(
        Guid Id, string Name, int CourseCount, int PublishedCourseCount);

    public sealed record CreateCourseTypeEntityRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        bool IsActive = true,
        int DisplayOrder = 0);

    public sealed record UpdateCourseTypeEntityRequest(
        [StringLength(100)] string? Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        bool? IsActive,
        int? DisplayOrder);

    public sealed record MergeCourseTypeEntityRequest([Required] Guid TargetCourseTypeId);
}