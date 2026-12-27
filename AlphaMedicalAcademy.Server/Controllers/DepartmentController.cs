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
[Route("api/v1/admin/departments")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class DepartmentController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDepartments(
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 200) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination parameters" });

        var query = dbContext.Departments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status == "active") query = query.Where(d => d.IsActive);
            else if (status == "inactive") query = query.Where(d => !d.IsActive);
        }
        else if (!includeInactive) query = query.Where(d => d.IsActive);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(d => d.Name.Contains(search) || d.Slug.Contains(search) || (d.Description != null && d.Description.Contains(search)));

        var total = await query.CountAsync(cancellationToken);
        var departments = await query
            .Include(d => d.DepartmentHead)
            .Include(d => d.AcademicPrograms)
            .OrderBy(d => d.DisplayOrder).ThenBy(d => d.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new DepartmentDto(
                d.Id, d.Name, d.NameFa, d.NamePs, d.Slug, d.Description, d.DescriptionFa, d.DescriptionPs,
                d.ImageUrl, d.DepartmentHeadId, d.DepartmentHead != null ? $"{d.DepartmentHead.FirstName} {d.DepartmentHead.LastName}" : null,
                d.ContactEmail, d.ContactPhone, d.OfficeLocation,
                d.DisplayOrder, d.IsActive, d.IsDeleted,
                d.Courses.Count(c => c.Status == CourseStatus.Published), 0, d.AcademicPrograms.Count(p => p.IsActive),
                d.CreatedAtUtc, d.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<DepartmentDto>(departments, page, pageSize, total));
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetDepartmentTree(CancellationToken cancellationToken)
    {
        var departments = await dbContext.Departments.AsNoTracking()
            .Where(d => d.IsActive)
            .Include(d => d.AcademicPrograms.Where(p => p.IsActive))
            .OrderBy(d => d.DisplayOrder).ThenBy(d => d.Name)
            .ToListAsync(cancellationToken);

        return Ok(departments.Select(d => new DepartmentTreeDto(
            d.Id, d.Name, d.NameFa, d.NamePs, d.Slug, d.Description, d.DescriptionFa, d.DescriptionPs,
            d.ImageUrl, d.DisplayOrder, d.IsActive,
            d.AcademicPrograms.Where(p => p.IsActive).Select(p => new AcademicProgramSummaryDto(
                p.Id, p.Name, p.NameFa, p.NamePs, p.Slug, p.Description, p.DescriptionFa, p.DescriptionPs, p.IsActive)).ToList(),
            d.Courses.Count(c => c.Status == CourseStatus.Published)
        )));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDepartment(Guid id, CancellationToken cancellationToken)
    {
        var department = await dbContext.Departments.AsNoTracking()
            .Include(d => d.DepartmentHead)
            .Include(d => d.AcademicPrograms)
            .Include(d => d.Courses).ThenInclude(c => c.Category)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        var courseCount = department.Courses.Count(c => c.Status == CourseStatus.Published);
        var instructorCount = await dbContext.CourseInstructors
            .Where(ci => ci.Course.DepartmentId == id && ci.IsCourseOwner)
            .Select(ci => ci.InstructorUserId)
            .Distinct()
            .CountAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new DepartmentDetailDto(
            department.Id, department.Name, department.NameFa, department.NamePs, department.Slug,
            department.Description, department.DescriptionFa, department.DescriptionPs,
            department.ImageUrl, department.DepartmentHeadId,
            department.DepartmentHead != null ? $"{department.DepartmentHead.FirstName} {department.DepartmentHead.LastName}" : null,
            department.ContactEmail, department.ContactPhone, department.OfficeLocation,
            department.DisplayOrder, department.IsActive, department.IsDeleted,
            department.Courses.Select(c => new DepartmentCourseSummary(c.Id, c.Title, c.Slug, c.Status.ToString())).ToList(),
            Array.Empty<DepartmentInstructorSummary>(),
            department.AcademicPrograms.Select(p => new DepartmentProgramSummary(p.Id, p.Name, p.NameFa, p.NamePs, p.Slug, p.IsActive)).ToList(),
            courseCount, instructorCount, department.AcademicPrograms.Count,
            department.CreatedAtUtc, department.UpdatedAtUtc
        ));
    }

    [HttpPost]
    public async Task<IActionResult> CreateDepartment(CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? GenerateSlug(request.Name) : request.Slug.ToLowerInvariant();
        if (await dbContext.Departments.AnyAsync(d => d.Slug == slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A department with this slug already exists" });

        var department = new Department
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            NameFa = request.NameFa?.Trim() ?? string.Empty,
            NamePs = request.NamePs?.Trim() ?? string.Empty,
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            DescriptionFa = request.DescriptionFa?.Trim() ?? string.Empty,
            DescriptionPs = request.DescriptionPs?.Trim() ?? string.Empty,
            ImageUrl = request.ImageUrl,
            DepartmentHeadId = request.DepartmentHeadId,
            ContactEmail = request.ContactEmail,
            ContactPhone = request.ContactPhone,
            OfficeLocation = request.OfficeLocation,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Departments.Add(department);
        await dbContext.SaveChangesAsync(cancellationToken);

        await AuditAsync(department.Id, "DepartmentCreated", "Department", department.Name, null,
            JsonSerializer.Serialize(new { department.Name, department.Slug, department.IsActive }), userId, cancellationToken);

        return CreatedAtAction(nameof(GetDepartment), new { id = department.Id }, new DepartmentDto(
            department.Id, department.Name, department.NameFa, department.NamePs, department.Slug,
            department.Description, department.DescriptionFa, department.DescriptionPs,
            department.ImageUrl, department.DepartmentHeadId, null,
            department.ContactEmail, department.ContactPhone, department.OfficeLocation,
            department.DisplayOrder, department.IsActive, department.IsDeleted,
            0, 0, 0, department.CreatedAtUtc, department.UpdatedAtUtc
        ));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateDepartment(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        var oldValues = new { department.Name, department.Slug, department.IsActive, department.DisplayOrder, department.IsDeleted };

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != department.Slug)
        {
            if (await dbContext.Departments.AnyAsync(d => d.Slug == request.Slug.ToLowerInvariant() && d.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A department with this slug already exists" });
            department.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null) department.Name = request.Name.Trim();
        if (request.NameFa != null) department.NameFa = request.NameFa.Trim();
        if (request.NamePs != null) department.NamePs = request.NamePs.Trim();
        if (request.Description != null) department.Description = request.Description.Trim();
        if (request.DescriptionFa != null) department.DescriptionFa = request.DescriptionFa.Trim();
        if (request.DescriptionPs != null) department.DescriptionPs = request.DescriptionPs.Trim();
        if (request.ImageUrl != null) department.ImageUrl = request.ImageUrl;
        if (request.DepartmentHeadId.HasValue) department.DepartmentHeadId = request.DepartmentHeadId.Value;
        if (request.ContactEmail != null) department.ContactEmail = request.ContactEmail;
        if (request.ContactPhone != null) department.ContactPhone = request.ContactPhone;
        if (request.OfficeLocation != null) department.OfficeLocation = request.OfficeLocation;
        if (request.DisplayOrder.HasValue) department.DisplayOrder = request.DisplayOrder.Value;
        if (request.IsActive.HasValue) department.IsActive = request.IsActive.Value;
        department.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        var newValues = new { department.Name, department.Slug, department.IsActive, department.DisplayOrder, department.IsDeleted };
        await AuditAsync(department.Id, "DepartmentUpdated", "Department", department.Name,
            JsonSerializer.Serialize(oldValues), JsonSerializer.Serialize(newValues), userId, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteDepartment(Guid id, [FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var department = await dbContext.Departments
            .Include(d => d.Courses)
            .Include(d => d.AcademicPrograms)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        if (!force && (department.Courses.Any() || department.AcademicPrograms.Any()))
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Cannot delete a department that has courses or programs.",
                Detail = $"This department has {department.Courses.Count} course(s) and {department.AcademicPrograms.Count} program(s). Use force=true to soft-delete instead."
            });

        if (force)
        {
            department.IsDeleted = true;
            department.DeletedAtUtc = DateTimeOffset.UtcNow;
            department.IsActive = false;
            department.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await AuditAsync(department.Id, "DepartmentSoftDeleted", "Department", department.Name,
                null, JsonSerializer.Serialize(new { department.IsDeleted }), userId, cancellationToken);
            return NoContent();
        }

        dbContext.Departments.Remove(department);
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(department.Id, "DepartmentDeleted", "Department", department.Name,
            JsonSerializer.Serialize(new { department.Name, department.Slug }), null, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> ArchiveDepartment(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        department.IsActive = false;
        department.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(department.Id, "DepartmentArchived", "Department", department.Name,
            null, JsonSerializer.Serialize(new { department.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateDepartment(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        department.IsActive = true;
        department.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(department.Id, "DepartmentActivated", "Department", department.Name,
            null, JsonSerializer.Serialize(new { department.IsActive }), userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/merge")]
    public async Task<IActionResult> MergeDepartment(Guid id, MergeDepartmentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var source = await dbContext.Departments
            .Include(d => d.Courses)
            .Include(d => d.AcademicPrograms)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (source is null) return NotFound(new ProblemDetails { Status = 404, Title = "Source department not found" });

        var target = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == request.TargetDepartmentId, cancellationToken);
        if (target is null) return NotFound(new ProblemDetails { Status = 404, Title = "Target department not found" });
        if (source.Id == target.Id) return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot merge a department into itself" });

        var courseCount = source.Courses.Count;
        foreach (var course in source.Courses)
        {
            course.DepartmentId = target.Id;
        }

        foreach (var program in source.AcademicPrograms)
        {
            program.DepartmentId = target.Id;
        }

        source.IsDeleted = true;
        source.DeletedAtUtc = DateTimeOffset.UtcNow;
        source.IsActive = false;
        source.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var mergeRecord = new TaxonomyMergeRecord
        {
            Id = Guid.NewGuid(),
            EntityType = "Department",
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

        await AuditAsync(source.Id, "DepartmentMerged", "Department", source.Name,
            JsonSerializer.Serialize(new { source.Id, source.Name, courseCount }),
            JsonSerializer.Serialize(new { target.Id, target.Name }), userId, cancellationToken);

        return Ok(new { message = $"Department '{source.Name}' merged into '{target.Name}'. {courseCount} course(s) reassigned." });
    }

    [HttpGet("{id:guid}/usage")]
    public async Task<IActionResult> GetDepartmentUsage(Guid id, CancellationToken cancellationToken)
    {
        var department = await dbContext.Departments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        var courseCount = await dbContext.Courses.CountAsync(c => c.DepartmentId == id, cancellationToken);
        var publishedCount = await dbContext.Courses.CountAsync(c => c.DepartmentId == id && c.Status == CourseStatus.Published, cancellationToken);
        var programCount = await dbContext.CourseAcademicPrograms.CountAsync(p => p.DepartmentId == id, cancellationToken);
        var activeProgramCount = await dbContext.CourseAcademicPrograms.CountAsync(p => p.DepartmentId == id && p.IsActive, cancellationToken);
        var instructorCount = await dbContext.CourseInstructors
            .Where(ci => ci.Course.DepartmentId == id && ci.IsCourseOwner)
            .Select(ci => ci.InstructorUserId)
            .Distinct()
            .CountAsync(cancellationToken);

        return Ok(new DepartmentUsageDto(
            department.Id, department.Name, courseCount, publishedCount,
            programCount, activeProgramCount, instructorCount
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
            .Where(a => a.EntityType == "Department");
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

    public sealed record DepartmentDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? ImageUrl, Guid? DepartmentHeadId, string? DepartmentHeadName,
        string? ContactEmail, string? ContactPhone, string? OfficeLocation,
        int DisplayOrder, bool IsActive, bool IsDeleted,
        int CourseCount, int InstructorCount, int ProgramCount,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record DepartmentTreeDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? ImageUrl, int DisplayOrder, bool IsActive,
        IReadOnlyCollection<AcademicProgramSummaryDto> AcademicPrograms,
        int PublishedCourseCount);

    public sealed record AcademicProgramSummaryDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs, bool IsActive);

    public sealed record DepartmentDetailDto(
        Guid Id, string Name, string NameFa, string NamePs, string Slug,
        string Description, string DescriptionFa, string DescriptionPs,
        string? ImageUrl, Guid? DepartmentHeadId, string? DepartmentHeadName,
        string? ContactEmail, string? ContactPhone, string? OfficeLocation,
        int DisplayOrder, bool IsActive, bool IsDeleted,
        IReadOnlyCollection<DepartmentCourseSummary> Courses,
        IReadOnlyCollection<DepartmentInstructorSummary> Instructors,
        IReadOnlyCollection<DepartmentProgramSummary> AcademicPrograms,
        int CourseCount, int InstructorCount, int ProgramCount,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record DepartmentCourseSummary(Guid Id, string Title, string Slug, string Status);
    public sealed record DepartmentInstructorSummary(Guid Id, string Name, string Email);
    public sealed record DepartmentProgramSummary(Guid Id, string Name, string NameFa, string NamePs, string Slug, bool IsActive);

    public sealed record DepartmentUsageDto(
        Guid Id, string Name, int CourseCount, int PublishedCourseCount,
        int ProgramCount, int ActiveProgramCount, int InstructorCount);

    public sealed record CreateDepartmentRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        string? ImageUrl,
        Guid? DepartmentHeadId,
        [StringLength(200)] string? ContactEmail,
        [StringLength(50)] string? ContactPhone,
        [StringLength(200)] string? OfficeLocation,
        int DisplayOrder = 0,
        bool IsActive = true);

    public sealed record UpdateDepartmentRequest(
        [StringLength(100)] string? Name,
        [StringLength(100)] string? NameFa,
        [StringLength(100)] string? NamePs,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        [StringLength(1000)] string? DescriptionFa,
        [StringLength(1000)] string? DescriptionPs,
        string? ImageUrl,
        Guid? DepartmentHeadId,
        [StringLength(200)] string? ContactEmail,
        [StringLength(50)] string? ContactPhone,
        [StringLength(200)] string? OfficeLocation,
        int? DisplayOrder,
        bool? IsActive);

    public sealed record MergeDepartmentRequest([Required] Guid TargetDepartmentId);
}