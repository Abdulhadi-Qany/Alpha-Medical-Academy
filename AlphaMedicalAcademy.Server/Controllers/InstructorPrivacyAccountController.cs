using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/settings")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorPrivacyAccountController(
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : ControllerBase
{
    private bool TryGetUserId(out Guid userId)
    {
        var idClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContextAccessor.HttpContext?.User.FindFirstValue("sub");
        return Guid.TryParse(idClaim, out userId);
    }

    // Privacy Settings
    [HttpGet("privacy")]
    public async Task<IActionResult> GetPrivacySettings(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await dbContext.Users.FindAsync([userId], cancellationToken);
        if (user is null) return NotFound();
        
        var profile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        var visibility = profile?.PublicVisibilityJson ?? "{}";
        
        return Ok(new
        {
            profileVisibility = user.ProfileVisibility,
            publicProfileFieldsJson = user.PublicProfileFieldsJson ?? "{}",
            instructorProfileVisibility = visibility,
            notificationPreferencesJson = user.NotificationPreferencesJson ?? "{}"
        });
    }

    [HttpPut("privacy")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdatePrivacySettings([FromBody] PrivacySettingsRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await dbContext.Users.FindAsync([userId], cancellationToken);
        if (user is null) return NotFound();
        
        var previousVisibility = user.ProfileVisibility;
        var previousFields = user.PublicProfileFieldsJson ?? "{}";
        
        user.ProfileVisibility = request.ProfileVisibility;
        user.PublicProfileFieldsJson = request.PublicProfileFieldsJson;
        
        await dbContext.SaveChangesAsync(cancellationToken);
        
        // Also update instructor profile visibility if provided
        if (!string.IsNullOrWhiteSpace(request.InstructorProfileVisibilityJson))
        {
            if (!Services.Instructor.InstructorProfileVisibility.Parse(request.InstructorProfileVisibilityJson).IsValid)
                return BadRequest(new ProblemDetails { Status = 400, Title = "Visibility must be a JSON object." });
            var profile = await dbContext.InstructorProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
            if (profile is not null)
            {
                profile.PublicVisibilityJson = request.InstructorProfileVisibilityJson;
                profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
        
        return Ok(new { user.ProfileVisibility, user.PublicProfileFieldsJson });
    }

    // Data Export Request
    [HttpPost("data-export")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RequestDataExport([FromBody] DataExportRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await dbContext.Users.FindAsync([userId], cancellationToken);
        if (user is null) return NotFound();
        
        // Check for existing pending request
        var existing = await dbContext.AccountDataExportRequests
            .FirstOrDefaultAsync(r => r.UserId == userId && r.Status == "Pending", cancellationToken);
        if (existing is not null)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = "A data export request is already pending." });
        }
        
        var exportRequest = new AccountDataExportRequest
        {
            UserId = userId,
            Status = "Pending",
            RequestedDataTypesJson = System.Text.Json.JsonSerializer.Serialize(request.DataTypes),
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7)
        };
        
        dbContext.AccountDataExportRequests.Add(exportRequest);
        await dbContext.SaveChangesAsync(cancellationToken);
        
        // TODO: Trigger background job to generate export
        // For now, return the request info
        return Accepted(new { exportRequest.Id, exportRequest.Status, exportRequest.RequestedAtUtc });
    }

    [HttpGet("data-export/{requestId:guid}")]
    public async Task<IActionResult> GetDataExportStatus(Guid requestId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var request = await dbContext.AccountDataExportRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.UserId == userId, cancellationToken);
        if (request is null) return NotFound();
        
        return Ok(request);
    }

    // Account Lifecycle Requests (Deactivation/Deletion)
    [HttpPost("account/deactivation")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RequestAccountDeactivation([FromBody] AccountLifecycleRequestRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await dbContext.Users.FindAsync([userId], cancellationToken);
        if (user is null) return NotFound();
        
        // Check for existing pending request
        var existing = await dbContext.AccountLifecycleRequests
            .FirstOrDefaultAsync(r => r.UserId == userId && r.RequestType == "Deactivation" && r.Status == "Pending", cancellationToken);
        if (existing is not null)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = "A deactivation request is already pending." });
        }
        
        // Check dependencies
        var dependencies = await GetAccountDependenciesAsync(userId, cancellationToken);
        
        var lifecycleRequest = new AccountLifecycleRequest
        {
            UserId = userId,
            RequestType = "Deactivation",
            Status = "Pending",
            Reason = request.Reason,
            DependenciesJson = System.Text.Json.JsonSerializer.Serialize(dependencies)
        };
        
        dbContext.AccountLifecycleRequests.Add(lifecycleRequest);
        await dbContext.SaveChangesAsync(cancellationToken);
        
        // Notify admin for review (in production, this would trigger a notification)
        // await NotifyAdminsAsync(lifecycleRequest, cancellationToken);
        
        return Accepted(new { lifecycleRequest.Id, lifecycleRequest.Status, lifecycleRequest.CreatedAtUtc });
    }

    [HttpPost("account/deletion")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RequestAccountDeletion([FromBody] AccountLifecycleRequestRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await dbContext.Users.FindAsync([userId], cancellationToken);
        if (user is null) return NotFound();
        
        // Check for existing pending request
        var existing = await dbContext.AccountLifecycleRequests
            .FirstOrDefaultAsync(r => r.UserId == userId && r.RequestType == "Deletion" && r.Status == "Pending", cancellationToken);
        if (existing is not null)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = "A deletion request is already pending." });
        }
        
        // Check dependencies
        var dependencies = await GetAccountDependenciesAsync(userId, cancellationToken);
        
        var lifecycleRequest = new AccountLifecycleRequest
        {
            UserId = userId,
            RequestType = "Deletion",
            Status = "Pending",
            Reason = request.Reason,
            DependenciesJson = System.Text.Json.JsonSerializer.Serialize(dependencies)
        };
        
        dbContext.AccountLifecycleRequests.Add(lifecycleRequest);
        await dbContext.SaveChangesAsync(cancellationToken);
        
        // Notify admin for review
        // await NotifyAdminsAsync(lifecycleRequest, cancellationToken);
        
        return Accepted(new { lifecycleRequest.Id, lifecycleRequest.Status, lifecycleRequest.CreatedAtUtc });
    }

    [HttpGet("account/lifecycle-requests")]
    public async Task<IActionResult> GetLifecycleRequests(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var requests = await dbContext.AccountLifecycleRequests
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        
        return Ok(requests);
    }

    [HttpGet("account/status")]
    public async Task<IActionResult> GetAccountStatus(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await dbContext.Users.FindAsync([userId], cancellationToken);
        if (user is null) return NotFound();
        
        var profile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        var ownedCourses = await dbContext.Courses
            .Where(c => c.InstructorUserId == userId)
            .CountAsync(cancellationToken);
        
        var activeEnrollments = await dbContext.Enrollments
            .Where(e => e.Course.InstructorUserId == userId && e.Status == EnrollmentStatus.Active)
            .CountAsync(cancellationToken);
        
        var pendingPayouts = await dbContext.InstructorPayouts
            .Where(p => p.InstructorProfileId == profile!.Id && p.Status == PayoutStatus.Pending)
            .CountAsync(cancellationToken);
        
        var upcomingLiveClasses = await dbContext.LiveClasses
            .Where(l => l.InstructorProfileId == profile!.Id && l.Status == LiveClassStatus.Scheduled && l.ScheduledAtUtc > DateTimeOffset.UtcNow)
            .CountAsync(cancellationToken);
        
        return Ok(new
        {
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.CreatedAtUtc,
            user.LifecycleState,
            user.IsDeactivated,
            user.DeactivatedAtUtc,
            user.DeletionRequestedAtUtc,
            user.DeletionScheduledForUtc,
            user.EmailConfirmed,
            profile?.PublicationState,
            profile?.IsVerified,
            OwnedCourses = ownedCourses,
            ActiveEnrollments = activeEnrollments,
            PendingPayouts = pendingPayouts,
            UpcomingLiveClasses = upcomingLiveClasses
        });
    }

    private async Task<List<string>> GetAccountDependenciesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var dependencies = new List<string>();
        var profile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        if (profile is not null)
        {
            var ownedCourses = await dbContext.Courses
                .Where(c => c.InstructorUserId == userId)
                .CountAsync(cancellationToken);
            if (ownedCourses > 0) dependencies.Add($"Owned courses: {ownedCourses}");
            
            var activeEnrollments = await dbContext.Enrollments
                .Where(e => e.Course.InstructorUserId == userId && e.Status == EnrollmentStatus.Active)
                .CountAsync(cancellationToken);
            if (activeEnrollments > 0) dependencies.Add($"Active student enrollments: {activeEnrollments}");
            
            var pendingPayouts = await dbContext.InstructorPayouts
                .Where(p => p.InstructorProfileId == profile.Id && p.Status == PayoutStatus.Pending)
                .CountAsync(cancellationToken);
            if (pendingPayouts > 0) dependencies.Add($"Pending payouts: {pendingPayouts}");
            
            var upcomingLiveClasses = await dbContext.LiveClasses
                .Where(l => l.InstructorProfileId == profile.Id && l.Status == LiveClassStatus.Scheduled && l.ScheduledAtUtc > DateTimeOffset.UtcNow)
                .CountAsync(cancellationToken);
            if (upcomingLiveClasses > 0) dependencies.Add($"Upcoming live classes: {upcomingLiveClasses}");
            
            var certificates = await dbContext.CourseCertificates
                .Where(c => c.Enrollment.Course.InstructorUserId == userId)
                .CountAsync(cancellationToken);
            if (certificates > 0) dependencies.Add($"Issued certificates: {certificates}");
        }
        
        return dependencies;
    }

    public sealed record PrivacySettingsRequest(
        ProfileVisibility ProfileVisibility,
        string PublicProfileFieldsJson,
        string InstructorProfileVisibilityJson);

    public sealed record DataExportRequest(string[] DataTypes);

    public sealed record AccountLifecycleRequestRequest(string Reason);
}