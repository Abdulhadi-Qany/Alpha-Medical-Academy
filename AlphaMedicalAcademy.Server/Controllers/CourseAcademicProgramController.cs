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
[Route("api/v1/admin/academic-programs")]
[Authorize(Roles = "SuperAdministrator,Administrator,AcademicManager")]
public sealed class CourseAcademicProgramController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ICacheInvalidationService cacheInvalidation) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAcademicPrograms(
        [FromQuery] bool includeInactive = false,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var query = dbContext.CourseAcademicPrograms.AsNoTracking();
        if (!includeInactive) query = query.Where(p => p.IsActive);
        if (departmentId.HasValue) query = query.Where(p => p.DepartmentId == departmentId.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Name.Contains(search) || p.Slug.Contains(search));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.DisplayOrder).ThenBy(p => p.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new CourseAcademicProgramDto(
                p.Id, p.Name, p.NameFa, p.NamePs, p.Slug, p.Description, p.DescriptionFa, p.DescriptionPs,
                p.DepartmentId, p.Department.Name,
                p.ProgramImageUrl, p.DurationYears, p.TotalCredits,
                p.IsActive, p.IsDeleted, p.DisplayOrder,
                p.Courses.Count(c => c.Status == CourseStatus.Published),
                p.CreatedAtUtc, p.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<CourseAcademicProgramDto>(items, page, pageSize, total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAcademicProgram(Guid id, CancellationToken cancellationToken)
    {
        var program = await dbContext.CourseAcademicPrograms.AsNoTracking()
            .Include(p => p.Department)
            .Include(p => p.Courses)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (program is null) return NotFound(new ProblemDetails { Status = 404, Title = "Academic program not found" });

        var courseCount = program.Courses.Count(c => c.Status == CourseStatus.Published);

        Response.Headers.CacheControl = "no-store";
        return Ok(new CourseAcademicProgramDetailDto(
            program.Id, program.Name, program.NameFa, program.NamePs, program.Slug,
            program.Description, program.DescriptionFa, program.DescriptionPs,
            program.DepartmentId, program.Department.Name,
            program.ProgramImageUrl, program.DurationYears, program.TotalCredits,
            program.IsActive, program.IsDeleted, program.DisplayOrder,
            program.Courses.Select(c => new CourseAcademicProgramCourseSummary(c.Id, c.Title, c.Slug, c.Status.ToString())).ToList(),
            courseCount,
            program.CreatedAtUtc, program.UpdatedAtUtc
        ));
    }

    [HttpPost]
    public async Task<IActionResult> CreateAcademicProgram(CreateAcademicProgramRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? GenerateSlug(request.Name) : request.Slug.ToLowerInvariant();
        if (await dbContext.CourseAcademicPrograms.AnyAsync(p => p.DepartmentId == request.DepartmentId && p.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "An academic program with this slug already exists in this department" });

        var nameExists = await dbContext.CourseAcademicPrograms.AnyAsync(p => p.DepartmentId == request.DepartmentId && p.Name == request.Name.Trim(), cancellationToken);
        if (nameExists) return Conflict(new ProblemDetails { Status = 409, Title = "An academic program with this name already exists in this department" });

        var program = new CourseAcademicProgram
        {
            Id = Guid.NewGuid(),
            DepartmentId = request.DepartmentId,
            Name = request.Name.Trim(),
            NameFa = request.NameFa?.Trim() ?? string.Empty,
            NamePs = request.NamePs?.Trim() ?? string.Empty,
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            DescriptionFa = request.DescriptionFa?.Trim() ?? string.Empty,
            DescriptionPs = request.DescriptionPs?.Trim() ?? string.Empty,
            ProgramImageUrl = request.ProgramImageUrl,
            DurationYears = request.DurationYears,
            TotalCredits = request.TotalCredits,
            IsActive = request.IsActive,
            DisplayOrder = request.DisplayOrder,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseAcademicPrograms.Add(program);
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/academic-programs", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(program.Id, "AcademicProgramCreated", "CourseAcademicProgram", program.Name, null,
            JsonSerializer.Serialize(new { program.Name, program.Slug, program.DepartmentId, program.IsActive }), userId, cancellationToken);

        return CreatedAtAction(nameof(GetAcademicProgram), new { id = program.Id }, new CourseAcademicProgramDto(
            program.Id, program.Name, program.NameFa, program.NamePs, program.Slug,
            program.Description, program.DescriptionFa, program.DescriptionPs,
            program.DepartmentId, department.Name,
            program.ProgramImageUrl, program.DurationYears, program.TotalCredits,
            program.IsActive, program.IsDeleted, program.DisplayOrder, 0,
            program.CreatedAtUtc, program.UpdatedAtUtc
        ));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAcademicProgram(Guid id, UpdateAcademicProgramRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var program = await dbContext.CourseAcademicPrograms
            .Include(p => p.Department)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (program is null) return NotFound(new ProblemDetails { Status = 404, Title = "Academic program not found" });

        var oldValues = new { program.Name, program.Slug, program.IsActive, program.DisplayOrder, program.IsDeleted };

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != program.Slug)
        {
            if (await dbContext.CourseAcademicPrograms.AnyAsync(p => p.DepartmentId == program.DepartmentId && p.Slug == request.Slug.ToLowerInvariant() && p.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "An academic program with this slug already exists in this department" });
            program.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null)
        {
            var newName = request.Name.Trim();
            var nameExists = await dbContext.CourseAcademicPrograms.AnyAsync(p => p.DepartmentId == program.DepartmentId && p.Id != id && p.Name == newName, cancellationToken);
            if (nameExists)
                return Conflict(new ProblemDetails { Status = 409, Title = "An academic program with this name already exists in this department" });
            program.Name = newName;
        }
        if (request.NameFa != null) program.NameFa = request.NameFa.Trim();
        if (request.NamePs != null) program.NamePs = request.NamePs.Trim();
        if (request.Description != null) program.Description = request.Description.Trim();
        if (request.DescriptionFa != null) program.DescriptionFa = request.DescriptionFa.Trim();
        if (request.DescriptionPs != null) program.DescriptionPs = request.DescriptionPs.Trim();
        if (request.ProgramImageUrl != null) program.ProgramImageUrl = request.ProgramImageUrl;
        if (request.DurationYears.HasValue) program.DurationYears = request.DurationYears.Value;
        if (request.TotalCredits.HasValue) program.TotalCredits = request.TotalCredits.Value;
        if (request.IsActive.HasValue) program.IsActive = request.IsActive.Value;
        if (request.DisplayOrder.HasValue) program.DisplayOrder = request.DisplayOrder.Value;
        program.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/academic-programs", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        var newValues = new { program.Name, program.Slug, program.IsActive, program.DisplayOrder, program.IsDeleted };
        await AuditAsync(program.Id, "AcademicProgramUpdated", "CourseAcademicProgram", program.Name,
            JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(newValues), userId, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAcademicProgram(Guid id, [FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var program = await dbContext.CourseAcademicPrograms
            .Include(p => p.Courses)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (program is null) return NotFound(new ProblemDetails { Status = 404, Title = "Academic program not found" });

        if (!force && program.Courses.Any())
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Cannot delete an academic program that has courses. Archive it instead.",
                Detail = $"This program has {program.Courses.Count} course(s). Use force=true to soft-delete instead."
            });

        if (force)
        {
            program.IsDeleted = true;
            program.DeletedAtUtc = DateTimeOffset.UtcNow;
            program.IsActive = false;
            program.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);

            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/academic-programs", cancellationToken);
            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
            await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

            await AuditAsync(program.Id, "AcademicProgramSoftDeleted", "CourseAcademicProgram", program.Name,
                null, JsonSerializer.Serialize(new { program.IsDeleted }), userId, cancellationToken);
            return NoContent();
        }

        dbContext.CourseAcademicPrograms.Remove(program);
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/academic-programs", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(program.Id, "AcademicProgramDeleted", "CourseAcademicProgram", program.Name,
            JsonSerializer.Serialize(new { program.Name, program.Slug }), null, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> ArchiveAcademicProgram(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var program = await dbContext.CourseAcademicPrograms.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (program is null) return NotFound(new ProblemDetails { Status = 404, Title = "Academic program not found" });

        program.IsActive = false;
        program.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/academic-programs", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(program.Id, "AcademicProgramArchived", "CourseAcademicProgram", program.Name,
            null, JsonSerializer.Serialize(new { program.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateAcademicProgram(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var program = await dbContext.CourseAcademicPrograms.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (program is null) return NotFound(new ProblemDetails { Status = 404, Title = "Academic program not found" });

        program.IsActive = true;
        program.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/academic-programs", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/facets", cancellationToken);

        await AuditAsync(program.Id, "AcademicProgramActivated", "CourseAcademicProgram", program.Name,
            null, JsonSerializer.Serialize(new { program.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/merge")]
    public async Task<IActionResult> MergeAcademicProgram(Guid id, MergeAcademicProgramRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var source = await dbContext.CourseAcademicPrograms
            .Include(p => p.Courses)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (source is null) return NotFound(new ProblemDetails { Status = 404, Title = "Source academic program not found" });

        var target = await dbContext.CourseAcademicPrograms.FirstOrDefaultAsync(p => p.Id == request.TargetAcademicProgramId, cancellationToken);
        if (target is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target academic program not found" });
        if (source.Id == target.Id) return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot merge an academic program into itself" });
        if (source.DepartmentId != target.DepartmentId) return BadRequest(new ProblemDetails { Status = 400, Title = "Both programs must belong to the same department" });

        var courseCount = source.Courses.Count;
        foreach (var course in source.Courses)
        {
            course.AcademicProgramId = target.Id;
        }

        source.IsDeleted = true;
        source.DeletedAtUtc = DateTimeOffset.UtcNow;
        source.IsActive = false;
        source.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var mergeRecord = new TaxonomyMergeRecord
        {
            Id = Guid.NewGuid(),
            EntityType = "CourseAcademicProgram",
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

        await AuditAsync(source.Id, "AcademicProgramMerged", "CourseAcademicProgram", source.Name,
            JsonSerializer.Serialize(new { source.Id, source.Name, courseCount }),
            JsonSerializer.Serialize(new { target.Id, target.Name }), userId, cancellationToken);

        return Ok(new { message = $"Academic program '{source.Name}' merged into '{target.Name}'. {courseCount} course(s) reassigned." });
    }

    [HttpGet("{id:guid}/usage")]
    public async Task<IActionResult> GetAcademicProgramUsage(Guid id, CancellationToken cancellationToken)
    {
        var program = await dbContext.CourseAcademicPrograms.AsNoTracking()
            .Include(p => p.Department)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (program is null) return NotFound(new ProblemDetails { Status = 404, Title = "Academic program not found" });

        var courseCount = await dbContext.Courses.CountAsync(c => c.AcademicProgramId == id, cancellationToken);
        var publishedCount = await dbContext.Courses.CountAsync(c => c.AcademicProgramId == id && c.Status == CourseStatus.Published, cancellationToken);

        return Ok(new CourseAcademicProgramUsageDto(
            program.Id, program.Name, program.Department.Name, courseCount, publishedCount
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
            .Where(a => a.EntityType == "CourseAcademicProgram");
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

    public sealed record CourseAcademicProgramDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid DepartmentId, string DepartmentName,
        string? ProgramImageUrl, int DurationYears, int TotalCredits,
        bool IsActive, bool IsDeleted, int DisplayOrder,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CourseAcademicProgramDetailDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        Guid DepartmentId, string DepartmentName,
        string? ProgramImageUrl, int DurationYears, int TotalCredits,
        bool IsActive, bool IsDeleted, int DisplayOrder,
        IReadOnlyCollection<CourseAcademicProgramCourseSummary> Courses,
        int CourseCount, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record CourseAcademicProgramCourseSummary(Guid Id, string Title, string Slug, string Status);

    public sealed record CourseAcademicProgramUsageDto(
        Guid Id, string Name, string DepartmentName, int CourseCount, int PublishedCourseCount);

    public sealed record CreateAcademicProgramRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [Required] Guid DepartmentId,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        string? ProgramImageUrl,
        int DurationYears = 0,
        int TotalCredits = 0,
        bool IsActive = true,
        int DisplayOrder = 0);

    public sealed record UpdateAcademicProgramRequest(
        [StringLength(100)] string? Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        string? ProgramImageUrl,
        int? DurationYears,
        int? TotalCredits,
        bool? IsActive,
        int? DisplayOrder);

    public sealed record MergeAcademicProgramRequest([Required] Guid TargetAcademicProgramId);
}