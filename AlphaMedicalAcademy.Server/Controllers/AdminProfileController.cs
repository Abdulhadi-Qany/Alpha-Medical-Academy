using System.ComponentModel.DataAnnotations;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/profiles")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class AdminProfileController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetProfile(Guid id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "The user was not found." });
        Response.Headers.CacheControl = "no-store";
        return Ok(await ProfileController.ToResponseAsync(userManager, user));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProfile(Guid id, ProfileController.ProfileUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "The user was not found." });
        ProfileController.ApplyEditableFields(user, request);
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityFailure(result);
        Response.Headers.CacheControl = "no-store";
        await AuditAsync(user.Id, "ProfileUpdatedByAdmin", user.Email, true, "Profile fields updated by administrator.", cancellationToken);
        return Ok(await ProfileController.ToResponseAsync(userManager, user));
    }

    [HttpPost("{id:guid}/verify-instructor")]
    public async Task<IActionResult> VerifyInstructor(Guid id, InstructorVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "The user was not found." });

        user.InstructorVerified = request.Verified;
        user.InstructorVerifiedAtUtc = request.Verified ? DateTimeOffset.UtcNow : null;
        user.InstructorVerificationNotes = ProfileController.Normalize(request.Notes);
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityFailure(result);
        await AuditAsync(user.Id, request.Verified ? "InstructorVerified" : "InstructorVerificationRevoked",
            user.Email, true, request.Notes, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(await ProfileController.ToResponseAsync(userManager, user));
    }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "The user was not found." });
        if (user.IsDeactivated)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This account is already deactivated." });

        user.IsDeactivated = true;
        user.DeactivatedAtUtc = DateTimeOffset.UtcNow;
        user.LifecycleState = AccountLifecycleState.Suspended;
        await userManager.UpdateAsync(user);
        await RevokeActiveTokensAsync(user.Id, cancellationToken);
        await AuditAsync(user.Id, "AccountDeactivated", user.Email, true,
            "An administrator deactivated the account.", cancellationToken);
        return Ok(new AdminProfileMessageResponse("The account has been deactivated."));
    }

    [HttpPost("{id:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "The user was not found." });
        if (!user.IsDeactivated)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This account is not deactivated." });

        user.IsDeactivated = false;
        user.DeactivatedAtUtc = null;
        user.LifecycleState = user.EmailConfirmed ? AccountLifecycleState.Active : AccountLifecycleState.PendingVerification;
        await userManager.UpdateAsync(user);
        await AuditAsync(user.Id, "AccountReactivated", user.Email, true,
            "An administrator reactivated the account.", cancellationToken);
        return Ok(new AdminProfileMessageResponse("The account has been reactivated."));
    }

    [HttpPost("{id:guid}/process-deletion")]
    public async Task<IActionResult> ProcessDeletion(Guid id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "The user was not found." });

        var scheduled = user.DeletionScheduledForUtc;
        if (scheduled is null || scheduled > DateTimeOffset.UtcNow)
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "This account is not yet eligible for deletion.",
                Detail = "The 30-day review period must elapse before the account can be deleted."
            });

        await AuditAsync(user.Id, "AccountDeleted", user.Email, true,
            "An administrator permanently deleted the account.", cancellationToken);
        user.LifecycleState = AccountLifecycleState.Deleted;
        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded) return IdentityFailure(result);
        return Ok(new AdminProfileMessageResponse("The account has been permanently deleted."));
    }

    private async Task RevokeActiveTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var tokens = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null && token.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens) token.RevokedAtUtc = now;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task AuditAsync(Guid userId, string eventType, string? email, bool succeeded,
        string? detail, CancellationToken cancellationToken)
    {
        var agent = Request.Headers.UserAgent.ToString();
        dbContext.SecurityAuditEvents.Add(new SecurityAuditEvent
        {
            Id = Guid.NewGuid(), UserId = userId, EventType = eventType, Email = email,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = agent.Length > 512 ? agent[..512] : agent,
            Detail = detail, Succeeded = succeeded, CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private IActionResult IdentityFailure(IdentityResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem(ModelState);
    }

    public sealed record InstructorVerificationRequest(bool Verified, [StringLength(2000)] string? Notes);

    public sealed record AdminProfileMessageResponse(string Message);
}