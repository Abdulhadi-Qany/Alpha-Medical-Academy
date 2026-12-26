using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Controllers;

using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/v1/auth")]
[Authorize]
[EnableRateLimiting("auth")]
public sealed class AccountSecurityController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    IEmailSender emailSender,
    IOptions<EmailDeliveryOptions> emailOptions,
    ICurrentUserService currentUserService) : ControllerBase
{
    private const string RefreshCookieName = "alpha_refresh";
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult GetCsrf([FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery)
    {
        var token = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Headers.CacheControl = "no-store";
        return Ok(new CsrfResponse(token.RequestToken ?? string.Empty));
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var now = DateTimeOffset.UtcNow;
        var sessions = await dbContext.RefreshTokens.AsNoTracking()
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null && token.ExpiresAtUtc > now)
            .OrderByDescending(token => token.LastUsedAtUtc ?? token.CreatedAtUtc)
            .Select(token => new SessionResponse(token.Id, token.DeviceLabel, token.IpAddress,
                token.UserAgent, token.CreatedAtUtc, token.LastUsedAtUtc, token.ExpiresAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(sessions);
    }

    [HttpDelete("sessions/{sessionId:guid}")]
    public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var session = await dbContext.RefreshTokens.SingleOrDefaultAsync(token => token.Id == sessionId
            && token.UserId == userId && token.RevokedAtUtc == null, cancellationToken);
        if (session is null) return NotFound();
        session.RevokedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(userId, "SessionRevoked", userManager.Users.FirstOrDefault(user => user.Id == userId)?.Email,
            true, "A refresh session was revoked.", cancellationToken);
        return NoContent();
    }

    [HttpPost("sessions/logout-all")]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var now = DateTimeOffset.UtcNow;
        var sessions = await dbContext.RefreshTokens.Where(token => token.UserId == userId
            && token.RevokedAtUtc == null).ToListAsync(cancellationToken);
        foreach (var session in sessions) session.RevokedAtUtc = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(userId, "LogoutAllDevices", null, true, "All refresh sessions were revoked.", cancellationToken);
        Response.Cookies.Delete("alpha_refresh", new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth" });
        return Ok(new SecurityMessageResponse("You have been signed out from all devices."));
    }

    [HttpPost("email-change/request")]
    public async Task<IActionResult> RequestEmailChange(EmailChangeRequestDto request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var normalized = request.NewEmail.Trim().ToUpperInvariant();
        if (await userManager.FindByEmailAsync(request.NewEmail.Trim()) is not null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "That email address is already in use." });

        var existing = await dbContext.EmailChangeRequests.Where(item => item.UserId == userId && item.CompletedAtUtc == null)
            .ToListAsync(cancellationToken);
        dbContext.EmailChangeRequests.RemoveRange(existing);

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var change = new EmailChangeRequest
        {
            Id = Guid.NewGuid(), UserId = userId, NewEmail = request.NewEmail.Trim(),
            TokenHash = TokenService.HashRefreshToken(rawToken),
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(2)
        };
        dbContext.EmailChangeRequests.Add(change);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (!emailOptions.Value.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails { Status = 503, Title = "Email delivery is not configured." });
        var url = $"{emailOptions.Value.ClientBaseUrl.TrimEnd('/')}/confirm-email-change#email={Uri.EscapeDataString(change.NewEmail)}&token={Uri.EscapeDataString(rawToken)}";
        await emailSender.SendAsync(change.NewEmail, "Verify your Alpha Medical Academy email change",
            $"<p>Hello {user.FirstName},</p><p>Confirm this email address for your account.</p><p><a href=\"{url}\">Confirm email change</a></p><p>This link expires in two hours.</p>", cancellationToken);
        await AuditAsync(userId, "EmailChangeRequested", user.Email, true, "Email change verification requested.", cancellationToken);
        return Accepted(new SecurityMessageResponse("Check the new email address for a verification link."));
    }

    [HttpPost("email-change/confirm")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmailChange(EmailChangeConfirmRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        var tokenHash = TokenService.HashRefreshToken(request.Token.Trim());
        var now = DateTimeOffset.UtcNow;
        var change = await dbContext.EmailChangeRequests.Include(item => item.User)
            .SingleOrDefaultAsync(item => item.TokenHash == tokenHash && item.CompletedAtUtc == null, cancellationToken);
        if (change is null || change.ExpiresAtUtc <= now)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The email change link is invalid or has expired." });
        if (await userManager.FindByEmailAsync(change.NewEmail) is not null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "That email address is already in use." });

        var setEmail = await userManager.SetEmailAsync(change.User, change.NewEmail);
        if (!setEmail.Succeeded)
        {
            foreach (var error in setEmail.Errors) ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }
        var setUserName = await userManager.SetUserNameAsync(change.User, change.NewEmail);
        if (!setUserName.Succeeded)
        {
            foreach (var error in setUserName.Errors) ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }
        change.User.EmailConfirmed = true;
        await userManager.UpdateAsync(change.User);
        change.CompletedAtUtc = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        await AuditAsync(change.UserId, "EmailChanged", change.NewEmail, true, "Account email address changed.", cancellationToken);
        return Ok(new SecurityMessageResponse("Your email address was changed."));
    }

    private async Task AuditAsync(Guid? userId, string eventType, string? email, bool succeeded,
        string? detail, CancellationToken cancellationToken)
    {
        dbContext.SecurityAuditEvents.Add(new SecurityAuditEvent
        {
            Id = Guid.NewGuid(), UserId = userId, EventType = eventType, Email = email,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(Request.Headers.UserAgent.ToString().Length, 512)],
            Detail = detail, Succeeded = succeeded, CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private bool TryGetUserId(out Guid userId) => currentUserService.TryGetUserId(out userId);

    public sealed record CsrfResponse(string RequestToken);
    public sealed record SessionResponse(Guid Id, string? DeviceLabel, string? IpAddress,
        string? UserAgent, DateTimeOffset CreatedAtUtc, DateTimeOffset? LastUsedAtUtc, DateTimeOffset ExpiresAtUtc);
    public sealed record EmailChangeRequestDto([Required, EmailAddress, StringLength(256)] string NewEmail);
    public sealed record EmailChangeConfirmRequest([Required, StringLength(4096, MinimumLength = 1)] string Email,
        [Required, StringLength(4096, MinimumLength = 1)] string Token);
    public sealed record DeleteAccountRequest([Required] string Password);
    public sealed record SecurityMessageResponse(string Message);

    [HttpPost("deletion/schedule")]
    public async Task<IActionResult> ScheduleAccountDeletion(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        
        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!passwordResult.Succeeded)
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid password." });

        if (user.DeletionRequestedAtUtc != null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Account deletion is already scheduled." });

        var deletionDate = DateTimeOffset.UtcNow.AddDays(30);
        user.DeletionRequestedAtUtc = DateTimeOffset.UtcNow;
        user.DeletionScheduledForUtc = deletionDate;
        await userManager.UpdateAsync(user);

        await RevokeActiveTokensAsync(userId, DateTimeOffset.UtcNow, cancellationToken);
        ClearRefreshCookie();
        
        await AuditAsync(userId, "AccountDeletionScheduled", user.Email, true, $"Account deletion scheduled for {deletionDate:O}.", cancellationToken);
        
        if (emailOptions.Value.IsConfigured)
        {
            try
            {
                await emailSender.SendAsync(user.Email!, "Account Deletion Scheduled - Alpha Medical Academy",
                    $"<p>Hello {System.Text.Encodings.Web.HtmlEncoder.Default.Encode(user.FirstName)},</p><p>Your account deletion has been scheduled for <strong>{deletionDate:MMMM dd, yyyy}</strong>. You can cancel this request before that date by signing in.</p><p>If this was not you, please contact support immediately.</p>", cancellationToken);
            }
            catch (EmailDeliveryException) { }
        }

        return Ok(new SecurityMessageResponse($"Account deletion scheduled for {deletionDate:MMMM dd, yyyy}. You can cancel this request before that date."));
    }

    [HttpPost("deletion/cancel")]
    public async Task<IActionResult> CancelAccountDeletion(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        
        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!passwordResult.Succeeded)
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid password." });

        if (user.DeletionRequestedAtUtc == null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "No account deletion is scheduled." });

        user.DeletionRequestedAtUtc = null;
        user.DeletionScheduledForUtc = null;
        await userManager.UpdateAsync(user);

        await AuditAsync(userId, "AccountDeletionCancelled", user.Email, true, "Account deletion request cancelled.", cancellationToken);
        
        return Ok(new SecurityMessageResponse("Account deletion cancelled. Your account is now active."));
    }

    [HttpPost("deletion/confirm")]
    public async Task<IActionResult> ConfirmAccountDeletion(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        
        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!passwordResult.Succeeded)
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid password." });

        if (user.DeletionRequestedAtUtc == null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "No account deletion is scheduled." });

        if (user.DeletionScheduledForUtc > DateTimeOffset.UtcNow)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Account deletion cannot be confirmed before the scheduled date. Wait until the scheduled date or cancel the request." });

        await RevokeActiveTokensAsync(userId, DateTimeOffset.UtcNow, cancellationToken);
        ClearRefreshCookie();

        user.IsDeactivated = true;
        user.DeactivatedAtUtc = DateTimeOffset.UtcNow;
        user.UserName = $"deleted_{user.Id}_{user.UserName}";
        user.Email = $"deleted_{user.Id}_{user.Email}";
        user.NormalizedUserName = user.UserName?.ToUpperInvariant();
        user.NormalizedEmail = user.Email?.ToUpperInvariant();
        user.PhoneNumber = null;
        user.FirstName = "Deleted";
        user.LastName = "User";
        user.ProfileImageUrl = null;
        user.Biography = null;
        user.Country = null;
        user.Address = null;
        user.DateOfBirth = null;
        user.EmailConfirmed = false;
        user.PhoneNumberConfirmed = false;
        user.TwoFactorEnabled = false;
        
        await userManager.UpdateAsync(user);
        await userManager.RemoveFromRolesAsync(user, await userManager.GetRolesAsync(user));
        
        await AuditAsync(userId, "AccountDeleted", null, true, "Account permanently deleted by user.", cancellationToken);
        
        return Ok(new SecurityMessageResponse("Your account has been permanently deleted."));
    }

    private async Task RevokeActiveTokensAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var activeTokens = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null && token.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void ClearRefreshCookie() => Response.Cookies.Delete(RefreshCookieName, new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/v1/auth"
    });
}
