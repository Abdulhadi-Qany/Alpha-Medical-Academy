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
[Authorize(Roles = "SuperAdministrator,Administrator,AcademicManager")]
public sealed class DepartmentController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken)
    {
        var departments = await dbContext.Departments.AsNoTracking()
            .Include(d => d.DepartmentHead)
            .Include(d => d.AcademicPrograms)
            .OrderBy(d => d.DisplayOrder)
            .ThenBy(d => d.Name)
            .Select(d => new DepartmentDto(
                d.Id, d.Name, d.Slug, d.Description, d.ImageUrl,
                d.DepartmentHeadId, d.DepartmentHead != null ? $"{d.DepartmentHead.FirstName} {d.DepartmentHead.LastName}" : null,
                d.ContactEmail, d.ContactPhone, d.OfficeLocation,
                d.DisplayOrder, d.IsActive,
                d.Courses.Count, 0, d.AcademicPrograms.Count,
                d.CreatedAtUtc, d.UpdatedAtUtc
            ))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(departments);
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
        Response.Headers.CacheControl = "no-store";
        return Ok(new DepartmentDetailDto(
            department.Id, department.Name, department.Slug, department.Description, department.ImageUrl,
            department.DepartmentHeadId, department.DepartmentHead != null ? $"{department.DepartmentHead.FirstName} {department.DepartmentHead.LastName}" : null,
            department.ContactEmail, department.ContactPhone, department.OfficeLocation,
            department.DisplayOrder, department.IsActive,
            department.Courses.Select(c => new DepartmentCourseSummary(c.Id, c.Title, c.Slug, c.Status.ToString())).ToList(),
            Array.Empty<DepartmentInstructorSummary>(),
            department.AcademicPrograms.Select(p => new DepartmentProgramSummary(p.Id, p.Name, p.Slug, p.IsActive)).ToList(),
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
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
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
        return CreatedAtAction(nameof(GetDepartment), new { id = department.Id }, new DepartmentDto(
            department.Id, department.Name, department.Slug, department.Description, department.ImageUrl,
            department.DepartmentHeadId, null, department.ContactEmail, department.ContactPhone,
            department.OfficeLocation, department.DisplayOrder, department.IsActive,
            0, 0, 0, department.CreatedAtUtc, department.UpdatedAtUtc
        ));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateDepartment(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != department.Slug)
        {
            if (await dbContext.Departments.AnyAsync(d => d.Slug == request.Slug.ToLowerInvariant() && d.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A department with this slug already exists" });
            department.Slug = request.Slug.ToLowerInvariant();
        }

        if (request.Name != null) department.Name = request.Name.Trim();
        if (request.Description != null) department.Description = request.Description.Trim();
        if (request.ImageUrl != null) department.ImageUrl = request.ImageUrl;
        if (request.DepartmentHeadId.HasValue) department.DepartmentHeadId = request.DepartmentHeadId.Value;
        if (request.ContactEmail != null) department.ContactEmail = request.ContactEmail;
        if (request.ContactPhone != null) department.ContactPhone = request.ContactPhone;
        if (request.OfficeLocation != null) department.OfficeLocation = request.OfficeLocation;
        if (request.DisplayOrder.HasValue) department.DisplayOrder = request.DisplayOrder.Value;
        if (request.IsActive.HasValue) department.IsActive = request.IsActive.Value;
        department.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteDepartment(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var department = await dbContext.Departments
            .Include(d => d.Courses)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department not found" });

        if (department.Courses.Any())
            return Conflict(new ProblemDetails { Status = 409, Title = "Cannot delete a department that has courses. Archive it instead." });

        dbContext.Departments.Remove(department);
        await dbContext.SaveChangesAsync(cancellationToken);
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
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string GenerateSlug(string name) =>
        name.ToLowerInvariant().Trim().Replace(" ", "-").Replace("&", "and");

    public sealed record DepartmentDto(
        Guid Id, string Name, string Slug, string Description, string? ImageUrl,
        Guid? DepartmentHeadId, string? DepartmentHeadName,
        string? ContactEmail, string? ContactPhone, string? OfficeLocation,
        int DisplayOrder, bool IsActive,
        int CourseCount, int InstructorCount, int ProgramCount,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record DepartmentDetailDto(
        Guid Id, string Name, string Slug, string Description, string? ImageUrl,
        Guid? DepartmentHeadId, string? DepartmentHeadName,
        string? ContactEmail, string? ContactPhone, string? OfficeLocation,
        int DisplayOrder, bool IsActive,
        IReadOnlyCollection<DepartmentCourseSummary> Courses,
        IReadOnlyCollection<DepartmentInstructorSummary> Instructors,
        IReadOnlyCollection<DepartmentProgramSummary> AcademicPrograms,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record DepartmentCourseSummary(Guid Id, string Title, string Slug, string Status);
    public sealed record DepartmentInstructorSummary(Guid Id, string Name, string Email);
    public sealed record DepartmentProgramSummary(Guid Id, string Name, string Slug, bool IsActive);

    public sealed record CreateDepartmentRequest(
        [Required, StringLength(100)] string Name,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        string? ImageUrl,
        Guid? DepartmentHeadId,
        [StringLength(200)] string? ContactEmail,
        [StringLength(50)] string? ContactPhone,
        [StringLength(200)] string? OfficeLocation,
        int DisplayOrder = 0,
        bool IsActive = true);

    public sealed record UpdateDepartmentRequest(
        [StringLength(100)] string? Name,
        [StringLength(120)] string? Slug,
        [StringLength(1000)] string? Description,
        string? ImageUrl,
        Guid? DepartmentHeadId,
        [StringLength(200)] string? ContactEmail,
        [StringLength(50)] string? ContactPhone,
        [StringLength(200)] string? OfficeLocation,
        int? DisplayOrder,
        bool? IsActive);
}