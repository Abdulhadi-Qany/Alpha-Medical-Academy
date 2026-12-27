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
[Route("api/v1/admin/tags")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class TagsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetTags(
        [FromQuery] TagType? type = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var query = dbContext.Tags.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status == "active") query = query.Where(t => t.IsActive);
            else if (status == "inactive") query = query.Where(t => !t.IsActive);
        }
        else if (!includeInactive) query = query.Where(t => t.IsActive);
        if (type.HasValue) query = query.Where(t => t.Type == type.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(t => t.Name.Contains(search) || t.Slug.Contains(search) || (t.Description != null && t.Description.Contains(search)));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new TagDto(
                t.Id, t.Name, t.NameFa, t.NamePs, t.Slug, t.Description, t.DescriptionFa, t.DescriptionPs,
                t.Type, t.Color, t.IsActive, t.IsSystem, t.IsDeleted, t.DisplayOrder,
                t.CourseTags.Count(ct => ct.Course.Status == CourseStatus.Published),
                t.CreatedAtUtc, t.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<TagDto>(items, page, pageSize, total));
    }

    [HttpGet("types")]
    public IActionResult GetTagTypes()
    {
        return Ok(Enum.GetValues<TagType>().Select(t => new { value = t.ToString(), label = t.ToString() }));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTag(Guid id, CancellationToken cancellationToken)
    {
        var tag = await dbContext.Tags.AsNoTracking()
            .Include(t => t.CourseTags).ThenInclude(ct => ct.Course)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tag is null) return NotFound(new ProblemDetails { Status = 404, Title = "Tag not found" });

        var courseCount = tag.CourseTags.Count(ct => ct.Course.Status == CourseStatus.Published);

        Response.Headers.CacheControl = "no-store";
        return Ok(new TagDetailDto(
            tag.Id, tag.Name, tag.NameFa, tag.NamePs, tag.Slug, tag.Description, tag.DescriptionFa, tag.DescriptionPs,
            tag.Type, tag.Color, tag.IsActive, tag.IsSystem, tag.IsDeleted, tag.DisplayOrder,
            tag.CourseTags.Where(ct => ct.Course.Status == CourseStatus.Published)
                .Select(ct => new TagCourseSummary(ct.Course.Id, ct.Course.Title, ct.Course.Slug)).ToList(),
            courseCount,
            tag.CreatedAtUtc, tag.UpdatedAtUtc
        ));
    }

    [HttpPost]
    public async Task<IActionResult> CreateTag(CreateTagRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? GenerateSlug(request.Name) : request.Slug.ToLowerInvariant();
        if (await dbContext.Tags.AnyAsync(t => t.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A tag with this slug already exists" });

        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            NameFa = request.NameFa?.Trim() ?? string.Empty,
            NamePs = request.NamePs?.Trim() ?? string.Empty,
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            DescriptionFa = request.DescriptionFa?.Trim() ?? string.Empty,
            DescriptionPs = request.DescriptionPs?.Trim() ?? string.Empty,
            Type = request.Type,
            Color = request.Color ?? "#3B82F6",
            IsActive = request.IsActive,
            IsSystem = false,
            DisplayOrder = request.DisplayOrder,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Tags.Add(tag);
        await dbContext.SaveChangesAsync(cancellationToken);

        await AuditAsync(tag.Id, "TagCreated", "Tag", tag.Name, null,
            JsonSerializer.Serialize(new { tag.Name, tag.Slug, tag.Type, tag.IsActive }), userId, cancellationToken);

        return CreatedAtAction(nameof(GetTag), new { id = tag.Id }, new TagDto(
            tag.Id, tag.Name, tag.NameFa, tag.NamePs, tag.Slug,
            tag.Description, tag.DescriptionFa, tag.DescriptionPs,
            tag.Type, tag.Color, tag.IsActive, tag.IsSystem, tag.IsDeleted, tag.DisplayOrder, 0,
            tag.CreatedAtUtc, tag.UpdatedAtUtc
        ));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateTag(Guid id, UpdateTagRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var tag = await dbContext.Tags.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tag is null) return NotFound(new ProblemDetails { Status = 404, Title = "Tag not found" });

        if (tag.IsSystem) return Conflict(new ProblemDetails { Status = 409, Title = "System tags cannot be modified" });

        var oldValues = new { tag.Name, tag.Slug, tag.Type, tag.IsActive, tag.DisplayOrder, tag.IsDeleted };

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != tag.Slug)
        {
            if (await dbContext.Tags.AnyAsync(t => t.Slug == request.Slug.ToLowerInvariant() && t.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A tag with this slug already exists" });
            tag.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null) tag.Name = request.Name.Trim();
        if (request.NameFa != null) tag.NameFa = request.NameFa.Trim();
        if (request.NamePs != null) tag.NamePs = request.NamePs.Trim();
        if (request.Description != null) tag.Description = request.Description.Trim();
        if (request.DescriptionFa != null) tag.DescriptionFa = request.DescriptionFa.Trim();
        if (request.DescriptionPs != null) tag.DescriptionPs = request.DescriptionPs.Trim();
        if (request.Type.HasValue) tag.Type = request.Type.Value;
        if (request.Color != null) tag.Color = request.Color;
        if (request.IsActive.HasValue) tag.IsActive = request.IsActive.Value;
        if (request.DisplayOrder.HasValue) tag.DisplayOrder = request.DisplayOrder.Value;
        tag.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        var newValues = new { tag.Name, tag.Slug, tag.Type, tag.IsActive, tag.DisplayOrder, tag.IsDeleted };
        await AuditAsync(tag.Id, "TagUpdated", "Tag", tag.Name,
            JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(newValues), userId, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTag(Guid id, [FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var tag = await dbContext.Tags
            .Include(t => t.CourseTags)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tag is null) return NotFound(new ProblemDetails { Status = 404, Title = "Tag not found" });

        if (tag.IsSystem) return Conflict(new ProblemDetails { Status = 409, Title = "System tags cannot be deleted" });

        if (!force && tag.CourseTags.Any())
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Cannot delete a tag that is assigned to courses. Archive it instead.",
                Detail = $"This tag is assigned to {tag.CourseTags.Count} course(s). Use force=true to soft-delete instead."
            });

        if (force)
        {
            tag.IsDeleted = true;
            tag.DeletedAtUtc = DateTimeOffset.UtcNow;
            tag.IsActive = false;
            tag.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await AuditAsync(tag.Id, "TagSoftDeleted", "Tag", tag.Name,
                null, JsonSerializer.Serialize(new { tag.IsDeleted }), userId, cancellationToken);
            return NoContent();
        }

        dbContext.Tags.Remove(tag);
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(tag.Id, "TagDeleted", "Tag", tag.Name,
            JsonSerializer.Serialize(new { tag.Name, tag.Slug }), null, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> ArchiveTag(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var tag = await dbContext.Tags.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tag is null) return NotFound(new ProblemDetails { Status = 404, Title = "Tag not found" });

        if (tag.IsSystem) return Conflict(new ProblemDetails { Status = 409, Title = "System tags cannot be archived" });

        tag.IsActive = false;
        tag.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(tag.Id, "TagArchived", "Tag", tag.Name,
            null, JsonSerializer.Serialize(new { tag.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateTag(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var tag = await dbContext.Tags.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tag is null) return NotFound(new ProblemDetails { Status = 404, Title = "Tag not found" });

        tag.IsActive = true;
        tag.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(tag.Id, "TagActivated", "Tag", tag.Name,
            null, JsonSerializer.Serialize(new { tag.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/merge")]
    public async Task<IActionResult> MergeTag(Guid id, MergeTagRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var source = await dbContext.Tags
            .Include(t => t.CourseTags)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (source is null) return NotFound(new ProblemDetails { Status = 404, Title = "Source tag not found" });

        var target = await dbContext.Tags.FirstOrDefaultAsync(t => t.Id == request.TargetTagId, cancellationToken);
        if (target is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target tag not found" });
        if (source.Id == target.Id) return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot merge a tag into itself" });
        if (source.Type != target.Type) return BadRequest(new ProblemDetails { Status = 400, Title = "Both tags must be of the same type" });

        var courseCount = source.CourseTags.Count;
        foreach (var ct in source.CourseTags)
        {
            var existing = await dbContext.CourseTags
                .FirstOrDefaultAsync(ct => ct.CourseId == ct.CourseId && ct.TagId == target.Id, cancellationToken);
            if (existing is null)
            {
                ct.TagId = target.Id;
            }
            else
            {
                dbContext.CourseTags.Remove(ct);
            }
        }

        source.IsDeleted = true;
        source.DeletedAtUtc = DateTimeOffset.UtcNow;
        source.IsActive = false;
        source.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var mergeRecord = new TaxonomyMergeRecord
        {
            Id = Guid.NewGuid(),
            EntityType = "Tag",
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

        await AuditAsync(source.Id, "TagMerged", "Tag", source.Name,
            JsonSerializer.Serialize(new { source.Id, source.Name, courseCount }),
            JsonSerializer.Serialize(new { target.Id, target.Name }), userId, cancellationToken);

        return Ok(new { message = $"Tag '{source.Name}' merged into '{target.Name}'. {courseCount} course assignment(s) reassigned." });
    }

    [HttpGet("{id:guid}/usage")]
    public async Task<IActionResult> GetTagUsage(Guid id, CancellationToken cancellationToken)
    {
        var tag = await dbContext.Tags.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tag is null) return NotFound(new ProblemDetails { Status = 404, Title = "Tag not found" });

        var courseCount = await dbContext.CourseTags.CountAsync(ct => ct.TagId == id, cancellationToken);
        var publishedCount = await dbContext.CourseTags
            .Where(ct => ct.TagId == id)
            .CountAsync(ct => ct.Course.Status == CourseStatus.Published, cancellationToken);

        return Ok(new TagUsageDto(
            tag.Id, tag.Name, tag.Type, courseCount, publishedCount
        ));
    }

    [HttpPost("seed-system-tags")]
    public async Task<IActionResult> SeedSystemTags(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var systemTags = new[]
        {
            // Levels
            new { Name = "Beginner", Type = TagType.Level, Color = "#22C55E" },
            new { Name = "Intermediate", Type = TagType.Level, Color = "#F59E0B" },
            new { Name = "Advanced", Type = TagType.Level, Color = "#EF4444" },
            // Languages
            new { Name = "English", Type = TagType.Language, Color = "#3B82F6" },
            new { Name = "Dari", Type = TagType.Language, Color = "#8B5CF6" },
            new { Name = "Pashto", Type = TagType.Language, Color = "#EC4899" },
            // Audiences
            new { Name = "Students", Type = TagType.Audience, Color = "#06B6D4" },
            new { Name = "Professionals", Type = TagType.Audience, Color = "#84CC16" },
            new { Name = "Faculty", Type = TagType.Audience, Color = "#F97316" },
            // Learning Formats
            new { Name = "Video", Type = TagType.LearningFormat, Color = "#E11D48" },
            new { Name = "Text", Type = TagType.LearningFormat, Color = "#0EA5E9" },
            new { Name = "Interactive", Type = TagType.LearningFormat, Color = "#8B5CF6" },
            new { Name = "Live Session", Type = TagType.LearningFormat, Color = "#10B981" },
            new { Name = "PDF", Type = TagType.LearningFormat, Color = "#F59E0B" },
            new { Name = "Quiz", Type = TagType.LearningFormat, Color = "#EC4899" },
            new { Name = "Assignment", Type = TagType.LearningFormat, Color = "#6366F1" },
            // Topics
            new { Name = "Anatomy", Type = TagType.Topic, Color = "#DC2626" },
            new { Name = "Physiology", Type = TagType.Topic, Color = "#EA580C" },
            new { Name = "Biochemistry", Type = TagType.Topic, Color = "#CA8A04" },
            new { Name = "Pharmacology", Type = TagType.Topic, Color = "#16A34A" },
            new { Name = "Pathology", Type = TagType.Topic, Color = "#0D9488" },
            new { Name = "Microbiology", Type = TagType.Topic, Color = "#0284C7" },
            new { Name = "Clinical Skills", Type = TagType.Topic, Color = "#7C3AED" },
            new { Name = "Public Health", Type = TagType.Topic, Color = "#DB2777" },
            new { Name = "Nursing", Type = TagType.Topic, Color = "#C026D3" },
        };

        var created = 0;
        foreach (var st in systemTags)
        {
            var slug = GenerateSlug(st.Name);
            if (!await dbContext.Tags.AnyAsync(t => t.Slug == slug, cancellationToken))
            {
                var tag = new Tag
                {
                    Id = Guid.NewGuid(),
                    Name = st.Name,
                    NameFa = st.Name,
                    NamePs = st.Name,
                    Slug = slug,
                    Description = string.Empty,
                    DescriptionFa = string.Empty,
                    DescriptionPs = string.Empty,
                    Type = st.Type,
                    Color = st.Color,
                    IsActive = true,
                    IsSystem = true,
                    DisplayOrder = 0,
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };
                dbContext.Tags.Add(tag);
                created++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(Guid.Empty, "SystemTagsSeeded", "Tag", "System Tags", null,
            JsonSerializer.Serialize(new { created }), userId, cancellationToken);

        return Ok(new { message = $"Seeded {created} system tags" });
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
            .Where(a => a.EntityType == "Tag");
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

    public sealed record TagDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        TagType Type, string Color, bool IsActive, bool IsSystem, bool IsDeleted, int DisplayOrder,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record TagDetailDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        TagType Type, string Color, bool IsActive, bool IsSystem, bool IsDeleted, int DisplayOrder,
        IReadOnlyCollection<TagCourseSummary> Courses,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record TagCourseSummary(Guid Id, string Title, string Slug);

    public sealed record TagUsageDto(
        Guid Id, string Name, TagType Type, int CourseCount, int PublishedCourseCount);

    public sealed record CreateTagRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        [Required] TagType Type,
        string? Color,
        bool IsActive = true,
        int DisplayOrder = 0);

    public sealed record UpdateTagRequest(
        [StringLength(100)] string? Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        TagType? Type,
        string? Color,
        bool? IsActive,
        int? DisplayOrder);

    public sealed record MergeTagRequest([Required] Guid TargetTagId);
}