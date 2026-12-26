using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/auth/mfa")]
[Authorize]
[EnableRateLimiting("auth")]
public sealed class MfaController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService) : ControllerBase
{
    private const string RefreshCookieName = "alpha_refresh";
    private static readonly string AuthenticatorProvider = TokenOptions.DefaultAuthenticatorProvider;

    [HttpGet]
    public async Task<IActionResult> GetStatus()
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        Response.Headers.CacheControl = "no-store";
        return Ok(new StatusResponse(await userManager.GetTwoFactorEnabledAsync(user)));
    }

    [HttpGet("setup")]
    public async Task<IActionResult> GetSetup()
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (await userManager.GetTwoFactorEnabledAsync(user))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Multi-factor authentication is already enabled." });

        var key = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            var result = await userManager.ResetAuthenticatorKeyAsync(user);
            if (!result.Succeeded) return IdentityFailure(result);
            key = await userManager.GetAuthenticatorKeyAsync(user);
        }
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("The authenticator key was not created.");

        Response.Headers.CacheControl = "no-store";
        var issuer = Uri.EscapeDataString("Alpha Medical Academy");
        var account = Uri.EscapeDataString(user.Email ?? user.UserName ?? user.Id.ToString());
        var provisioningUri = $"otpauth://totp/{issuer}:{account}?secret={Uri.EscapeDataString(key)}&issuer={issuer}&digits=6";
        return Ok(new SetupResponse(key, provisioningUri));
    }

    [HttpPost("enable")]
    public async Task<IActionResult> Enable(AuthenticatorCodeRequest request)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (await userManager.GetTwoFactorEnabledAsync(user))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Multi-factor authentication is already enabled." });

        var valid = await userManager.VerifyTwoFactorTokenAsync(user, AuthenticatorProvider, NormalizeCode(request.Code));
        if (!valid) return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "That authenticator code is invalid or expired. Try the current code from your authenticator app." });

        var result = await userManager.SetTwoFactorEnabledAsync(user, true);
        if (!result.Succeeded) return IdentityFailure(result);
        var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10)
            ?? throw new InvalidOperationException("Recovery codes could not be generated for the enabled account.");
        await RevokeActiveRefreshTokensAsync(user.Id);
        ClearRefreshCookie();
        Response.Headers.CacheControl = "no-store";
        return Ok(new RecoveryCodesResponse(recoveryCodes.ToArray()));
    }

    [HttpPost("recovery-codes")]
    public async Task<IActionResult> RegenerateRecoveryCodes(AuthenticatorCodeRequest request)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (!await userManager.GetTwoFactorEnabledAsync(user))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Enable multi-factor authentication before generating recovery codes." });

        var valid = await userManager.VerifyTwoFactorTokenAsync(user, AuthenticatorProvider, NormalizeCode(request.Code));
        if (!valid) return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "That authenticator code is invalid or expired." });
        var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10)
            ?? throw new InvalidOperationException("Recovery codes could not be generated.");
        Response.Headers.CacheControl = "no-store";
        return Ok(new RecoveryCodesResponse(recoveryCodes.ToArray()));
    }

    [HttpPost("disable")]
    public async Task<IActionResult> Disable(DisableMfaRequest request)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (!await userManager.GetTwoFactorEnabledAsync(user))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Multi-factor authentication is not enabled." });
        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!passwordResult.Succeeded)
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "The password or authenticator code is invalid." });

        var code = NormalizeCode(request.Code);
        var valid = await userManager.VerifyTwoFactorTokenAsync(user, AuthenticatorProvider, code);
        if (!valid)
        {
            var redeemed = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, code);
            valid = redeemed.Succeeded;
        }
        if (!valid)
        {
            await userManager.AccessFailedAsync(user);
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "The password or authenticator code is invalid." });
        }

        await userManager.ResetAccessFailedCountAsync(user);
        var result = await userManager.SetTwoFactorEnabledAsync(user, false);
        if (!result.Succeeded) return IdentityFailure(result);
        await userManager.ResetAuthenticatorKeyAsync(user);
        return NoContent();
    }

    private async Task RevokeActiveRefreshTokensAsync(Guid userId)
    {
        var now = DateTimeOffset.UtcNow;
        var tokens = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null && token.ExpiresAtUtc > now)
            .ToListAsync();
        foreach (var token in tokens) token.RevokedAtUtc = now;
        await dbContext.SaveChangesAsync();
    }

    private async Task<ApplicationUser?> GetCurrentUserAsync()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(rawId, out var userId) ? await userManager.FindByIdAsync(userId.ToString()) : null;
    }

    private void ClearRefreshCookie() => Response.Cookies.Delete(RefreshCookieName, new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/v1/auth"
    });

    private IActionResult IdentityFailure(IdentityResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem(ModelState);
    }

    private static string NormalizeCode(string code) => code.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);

    public sealed record StatusResponse(bool Enabled);

    public sealed record AuthenticatorCodeRequest([Required, StringLength(64, MinimumLength = 6)] string Code);

    public sealed record DisableMfaRequest(
        [Required] string Password,
        [Required, StringLength(64, MinimumLength = 6)] string Code);

    public sealed record SetupResponse(string SharedKey, string ProvisioningUri);

    public sealed record RecoveryCodesResponse(IReadOnlyCollection<string> RecoveryCodes);
}
