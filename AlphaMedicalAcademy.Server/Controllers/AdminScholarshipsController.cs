using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/scholarships")]
[Authorize(Policy = "scholarships.view")]
public sealed class AdminScholarshipsController(ApplicationDbContext dbContext, ScholarshipService scholarships) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var items = await dbContext.Scholarships.AsNoTracking()
            .Include(s => s.Courses)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
        return Ok(items.Select(s => new
        {
            s.Id,
            s.Name,
            s.Description,
            type = s.Type.ToString(),
            s.CoveragePercent,
            s.Currency,
            s.EligibilityCriteriaJson,
            s.DurationMonths,
            s.StartsAtUtc,
            s.EndsAtUtc,
            status = s.Status.ToString(),
            s.ApplicationOpen,
            courseIds = s.Courses.Select(c => c.CourseId)
        }));
    }

    [HttpPost]
    [Authorize(Policy = "scholarships.manage")]
    public async Task<IActionResult> Create([FromBody] ScholarshipRequest request, CancellationToken cancellationToken)
    {
        var scholarship = new Scholarship();
        Apply(scholarship, request);
        dbContext.Scholarships.Add(scholarship);
        await ReplaceCoursesAsync(scholarship, request, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { scholarship.Id });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "scholarships.manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ScholarshipRequest request, CancellationToken cancellationToken)
    {
        var scholarship = await dbContext.Scholarships.Include(s => s.Courses)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (scholarship is null) return NotFound();
        Apply(scholarship, request);
        await ReplaceCoursesAsync(scholarship, request, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { scholarship.Id });
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = "scholarships.manage")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        var scholarship = await dbContext.Scholarships.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (scholarship is null) return NotFound();
        scholarship.Status = ScholarshipStatus.Closed;
        scholarship.ApplicationOpen = false;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { scholarship.Id, status = scholarship.Status.ToString() });
    }

    [HttpGet("applications")]
    public async Task<IActionResult> Applications([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var parsed = Enum.TryParse<ScholarshipApplicationStatus>(status, ignoreCase: true, out var value) ? (ScholarshipApplicationStatus?)value : null;
        var applications = await scholarships.ListApplicationsAsync(parsed, cancellationToken);
        return Ok(applications.Select(a => new
        {
            a.Id,
            scholarshipId = a.ScholarshipId,
            scholarshipName = a.Scholarship.Name,
            studentId = a.StudentUserId,
            studentName = (a.Student.FirstName + " " + a.Student.LastName).Trim(),
            studentEmail = a.Student.Email,
            status = a.Status.ToString(),
            a.Statement,
            a.SupportingDocumentsJson,
            a.EligibilityAnswersJson,
            a.AwardedPercent,
            a.DecisionNotes,
            a.ReviewedAtUtc,
            a.CreatedAtUtc
        }));
    }

    [HttpPost("applications/{id:guid}/review")]
    [Authorize(Policy = "scholarships.manage")]
    public async Task<IActionResult> Review(Guid id, [FromBody] ReviewRequest request, CancellationToken cancellationToken)
    {
        var reviewerId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var rid) ? rid : Guid.Empty;
        try
        {
            var application = await scholarships.ReviewAsync(reviewerId, id, request.Approve, request.Notes, request.AwardedPercent, cancellationToken);
            return Ok(new { application.Id, status = application.Status.ToString(), application.AwardedPercent });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private static void Apply(Scholarship scholarship, ScholarshipRequest request)
    {
        scholarship.Name = request.Name.Trim();
        scholarship.Description = request.Description?.Trim() ?? string.Empty;
        scholarship.Type = Enum.TryParse<ScholarshipType>(request.Type, true, out var type) ? type : ScholarshipType.Partial;
        scholarship.CoveragePercent = request.CoveragePercent;
        scholarship.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim();
        scholarship.EligibilityCriteriaJson = string.IsNullOrWhiteSpace(request.EligibilityCriteriaJson) ? "[]" : request.EligibilityCriteriaJson;
        scholarship.DurationMonths = request.DurationMonths < 1 ? 1 : request.DurationMonths;
        scholarship.StartsAtUtc = request.StartsAtUtc;
        scholarship.EndsAtUtc = request.EndsAtUtc;
        scholarship.Status = Enum.TryParse<ScholarshipStatus>(request.Status, true, out var status) ? status : ScholarshipStatus.Draft;
        scholarship.ApplicationOpen = request.ApplicationOpen;
    }

    private async Task ReplaceCoursesAsync(Scholarship scholarship, ScholarshipRequest request, CancellationToken cancellationToken)
    {
        if (request.CourseIds is null) return;
        dbContext.ScholarshipCourses.RemoveRange(dbContext.ScholarshipCourses.Where(c => c.ScholarshipId == scholarship.Id));
        foreach (var courseId in request.CourseIds.Distinct())
            dbContext.ScholarshipCourses.Add(new ScholarshipCourse { Id = Guid.NewGuid(), ScholarshipId = scholarship.Id, CourseId = courseId });
        await Task.CompletedTask;
    }

    public sealed record ScholarshipRequest(
        string Name, string? Description, string? Type, decimal CoveragePercent, string? Currency,
        string? EligibilityCriteriaJson, int DurationMonths, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc,
        string? Status, bool ApplicationOpen, IReadOnlyList<Guid>? CourseIds);

    public sealed record ReviewRequest(bool Approve, string? Notes, decimal? AwardedPercent);
}