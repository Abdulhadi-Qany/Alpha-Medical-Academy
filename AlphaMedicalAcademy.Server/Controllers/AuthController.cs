using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Encodings.Web;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    TokenService tokenService,
    IEmailSender emailSender,
    IOptions<JwtSettings> jwtOptions,
    IOptions<EmailDeliveryOptions> emailOptions,
    INotificationService notifications,
    EmailTemplateService emailTemplates,
    SuspiciousLoginDetector suspiciousLoginDetector,
    ILogger<AuthController> logger,
    ICurrentUserService currentUserService,
    IWebHostEnvironment env) : ControllerBase
{
    private const string RefreshCookieName = "alpha_refresh";

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!emailOptions.Value.IsConfigured)
            return EmailDeliveryUnavailable();

        var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        if (!request.TermsAccepted)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "You must accept the terms to create an account." });
        if (request.Password != request.ConfirmPassword)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The passwords do not match." });

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            PhoneNumber = phone,
            PhoneNumberNormalized = phone,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Country = string.IsNullOrWhiteSpace(request.Country) ? null : request.Country.Trim(),
            TimeZone = string.IsNullOrWhiteSpace(request.TimeZone) ? null : request.TimeZone.Trim(),
            PreferredLanguage = string.IsNullOrWhiteSpace(request.PreferredLanguage) ? "en" : request.PreferredLanguage.Trim(),
            TermsAccepted = true,
            TermsAcceptedAtUtc = DateTimeOffset.UtcNow,
            LifecycleState = AccountLifecycleState.PendingVerification
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        dbContext.PasswordHistories.Add(new PasswordHistory
        {
            Id = Guid.NewGuid(), UserId = user.Id, PasswordHash = user.PasswordHash ?? string.Empty,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        var roleResult = await userManager.AddToRoleAsync(user, "Student");
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException($"Could not assign the default Student role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }

        var confirmationToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var confirmationUrl = BuildClientUrl("confirm-email", user.Email!, confirmationToken);
        try
        {
            await emailSender.SendAsync(user.Email!, "Confirm your Alpha Medical Academy account",
                CreateAccountEmailBody(user.FirstName, "Confirm your email address to activate your learner account.", "Confirm email", confirmationUrl), cancellationToken);
        }
        catch (EmailDeliveryException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Your account was created, but the confirmation email could not be delivered.",
                Detail = "Configure the email service or try resending the confirmation email before signing in."
            });
        }

        // In-app welcome + verification notices (email already sent above, so in-app only).
        await notifications.NotifyAsync(user.Id, NotificationCategory.Registration,
            "Welcome to Alpha Medical Academy", $"Hi {user.FirstName}, your account is ready. Confirm your email to start learning.",
            link: "/student", type: "Registration", dedupeKey: $"register:{user.Id}",
            channels: [], cancellationToken: cancellationToken);
        await notifications.NotifyAsync(user.Id, NotificationCategory.EmailVerification,
            "Confirm your email address", "Please confirm your email address to activate your learner account.",
            link: "/student", type: "EmailVerification", dedupeKey: $"verify:{user.Id}",
            channels: [], cancellationToken: cancellationToken);

        return Accepted(new MessageResponse("Check your email for a link to confirm your account before signing in."));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid email or password." });
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            dbContext.SecurityAuditEvents.Add(new SecurityAuditEvent
            {
                Id = Guid.NewGuid(), UserId = user.Id, EventType = "LoginFailed", Email = user.Email,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(Request.Headers.UserAgent.ToString().Length, 512)],
                Detail = "Password authentication failed.", Succeeded = false, CreatedAtUtc = DateTimeOffset.UtcNow
            });
            await dbContext.SaveChangesAsync();
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid email or password." });
        }
        if (user.IsSuspended)
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "This account is pending approval or has been suspended." });
        if (user.IsDeactivated)
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "This account has been deactivated. Contact the academy to request reactivation." });
        if (!user.EmailConfirmed)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Confirm your email before signing in.",
                Detail = "Use the confirmation link we emailed you or request a new one."
            });
        }
        if (await userManager.GetTwoFactorEnabledAsync(user))
        {
            return Ok(new MfaLoginChallengeResponse(true));
        }

        await suspiciousLoginDetector.DetectAsync(user, HttpContext, HttpContext.RequestAborted);
        dbContext.SecurityAuditEvents.Add(new SecurityAuditEvent
        {
            Id = Guid.NewGuid(), UserId = user.Id, EventType = "LoginSucceeded", Email = user.Email,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(Request.Headers.UserAgent.ToString().Length, 512)],
            Detail = "Password login succeeded.", Succeeded = true, CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync();
        return await CreateSessionAsync(user, request.RememberMe);
    }

    [HttpPost("login/mfa")]
    public async Task<IActionResult> CompleteMfaLogin(MfaLoginRequest request)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid email, password, or verification code." });

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded || !await userManager.GetTwoFactorEnabledAsync(user) || !user.EmailConfirmed)
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid email, password, or verification code." });
        if (user.IsDeactivated)
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "This account has been deactivated. Contact the academy to request reactivation." });

        var code = request.Code.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        var valid = await userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code);
        if (!valid)
        {
            var redeemed = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, code);
            valid = redeemed.Succeeded;
        }
        if (!valid)
        {
            await userManager.AccessFailedAsync(user);
            return Unauthorized(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Invalid email, password, or verification code." });
        }

        await userManager.ResetAccessFailedCountAsync(user);
        await suspiciousLoginDetector.DetectAsync(user, HttpContext, HttpContext.RequestAborted);
        return await CreateSessionAsync(user, request.RememberMe);
    }

    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation(EmailRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!emailOptions.Value.IsConfigured) return EmailDeliveryUnavailable();
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && !user.EmailConfirmed)
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var url = BuildClientUrl("confirm-email", user.Email!, token);
            try
            {
                await emailSender.SendAsync(user.Email!, "Confirm your Alpha Medical Academy account",
                    CreateAccountEmailBody(user.FirstName, "Confirm your email address to activate your learner account.", "Confirm email", url), cancellationToken);
            }
            catch (EmailDeliveryException)
            {
                logger.LogError("Confirmation email delivery failed.");
            }
        }

        return Accepted(new MessageResponse("If an unconfirmed account exists for that address, a confirmation email has been sent."));
    }

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The confirmation link is invalid or has expired." });
        if (user.EmailConfirmed) return Ok(new MessageResponse("Your email is already confirmed. You can sign in."));

        var result = await userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The confirmation link is invalid or has expired." });

        user.LifecycleState = AccountLifecycleState.Active;
        await userManager.UpdateAsync(user);
        await notifications.NotifyAsync(user.Id, NotificationCategory.Registration,
            "Email confirmed", "Your email address has been confirmed. You can now sign in and access all features.",
            link: "/student", type: "EmailConfirmed", dedupeKey: $"email-confirmed:{user.Id}",
            channels: [], cancellationToken: CancellationToken.None);

        return Ok(new MessageResponse("Your email is confirmed. You can now sign in."));
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!emailOptions.Value.IsConfigured) return EmailDeliveryUnavailable();
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is not null && user.EmailConfirmed)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var url = BuildClientUrl("reset-password", user.Email!, token);
            try
            {
                var dispatch = new NotificationDispatch(user.Id, user.Email, user.PhoneNumber, user.FirstName,
                    user.LastName, NotificationCategory.Account, "Reset your password",
                    "Use the secure link below to choose a new password.", url, "password-reset");
                var rendered = await emailTemplates.RenderAsync("password-reset", dispatch, cancellationToken);
                await emailSender.SendAsync(user.Email!, rendered.Subject, rendered.BodyHtml, cancellationToken);
            }
            catch (EmailDeliveryException)
            {
                logger.LogError("Password reset email delivery failed.");
            }
        }

        return Accepted(new MessageResponse("If a confirmed account exists for that address, password-reset instructions have been sent."));
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.EmailConfirmed)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The password reset link is invalid or has expired." });

        if (request.NewPassword != request.ConfirmPassword)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The passwords do not match." });
        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(error.Code, error.Description);
            return ValidationProblem(ModelState);
        }

        await AddPasswordHistoryAsync(user.Id, user.PasswordHash, cancellationToken);
        await RevokeActiveTokensAsync(user.Id, DateTimeOffset.UtcNow, cancellationToken);
        ClearRefreshCookie();
        return Ok(new MessageResponse("Your password has been updated. Sign in with your new password."));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken) || string.IsNullOrWhiteSpace(rawToken))
        {
            return NoContent();
        }

        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });

        var now = DateTimeOffset.UtcNow;
        var tokenHash = TokenService.HashRefreshToken(rawToken);
        var storedToken = await dbContext.RefreshTokens
            .Include(token => token.User)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            ClearRefreshCookie();
            return NoContent();
        }

        if (storedToken.RevokedAtUtc is not null)
        {
            await RevokeTokenFamilyAsync(storedToken.UserId, storedToken.FamilyId, now, cancellationToken);
            dbContext.SecurityAuditEvents.Add(new SecurityAuditEvent
            {
                Id = Guid.NewGuid(), UserId = storedToken.UserId, EventType = "RefreshTokenReuse",
                Email = storedToken.User.Email, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(Request.Headers.UserAgent.ToString().Length, 512)],
                Detail = "A previously rotated or revoked refresh token was reused.", Succeeded = false,
                CreatedAtUtc = now
            });
            await dbContext.SaveChangesAsync(cancellationToken);
            ClearRefreshCookie();
            return NoContent();
        }

        if (storedToken.ExpiresAtUtc <= now)
        {
            storedToken.RevokedAtUtc = now;
            await dbContext.SaveChangesAsync(cancellationToken);
            ClearRefreshCookie();
            return NoContent();
        }
        if (!storedToken.User.EmailConfirmed || storedToken.User.IsDeactivated || storedToken.User.IsSuspended)
        {
            await RevokeActiveTokensAsync(storedToken.UserId, now, cancellationToken);
            ClearRefreshCookie();
            return NoContent();
        }

        var replacementRawToken = TokenService.CreateRefreshToken();
        var replacementHash = TokenService.HashRefreshToken(replacementRawToken);
        storedToken.RevokedAtUtc = now;
        storedToken.ReplacedByTokenHash = replacementHash;
        storedToken.LastUsedAtUtc = now;
        dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = storedToken.UserId,
            FamilyId = storedToken.FamilyId,
            TokenHash = replacementHash,
            IsPersistent = storedToken.IsPersistent,
            DeviceLabel = storedToken.DeviceLabel,
            IpAddress = storedToken.IpAddress,
            UserAgent = storedToken.UserAgent,
            LastUsedAtUtc = now,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(jwtOptions.Value.RefreshTokenDays)
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            ClearRefreshCookie();
            return NoContent();
        }

        SetRefreshCookie(replacementRawToken, now.AddDays(jwtOptions.Value.RefreshTokenDays));
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        return Ok(new AuthResponse(await tokenService.CreateAccessTokenAsync(storedToken.User),
            await CreateUserResponseAsync(storedToken.User)));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var hasRefreshCookie = Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken) && !string.IsNullOrWhiteSpace(rawToken);

        if (hasRefreshCookie)
        {
            if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });

            var tokenHash = TokenService.HashRefreshToken(rawToken!);
            var storedToken = await dbContext.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash);
            if (storedToken is not null && storedToken.RevokedAtUtc is null)
            {
                var now = DateTimeOffset.UtcNow;
                await RevokeTokenFamilyAsync(storedToken.UserId, storedToken.FamilyId, now);
                storedToken.RevokedAtUtc = now;
                await dbContext.SaveChangesAsync();
            }
        }

        ClearRefreshCookie();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var email = User.FindFirstValue(JwtRegisteredClaimNames.Email);
        if (!Guid.TryParse(userId, out var id) || string.IsNullOrWhiteSpace(email))
        {
            return Unauthorized();
        }

        return Ok(new UserResponse(id, email, User.FindFirstValue("given_name") ?? string.Empty,
            User.FindFirstValue("family_name") ?? string.Empty,
            User.FindAll("role").Select(claim => claim.Value).Distinct(StringComparer.Ordinal).ToArray(),
            User.FindAll(PermissionCatalog.ClaimType).Select(claim => claim.Value).Distinct(StringComparer.Ordinal).ToArray()));
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(ProfileRequest request)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        if (request.PreferredDisplayName is not null)
            user.PreferredDisplayName = request.PreferredDisplayName.Trim();
        if (request.PhoneNumber is not null)
            user.PhoneNumber = request.PhoneNumber.Trim();
        if (request.Country is not null)
            user.Country = request.Country.Trim();
        if (request.City is not null)
            user.City = request.City.Trim();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityFailure(result);
        return Ok(await CreateUserResponseAsync(user));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) return IdentityFailure(result);

        await AddPasswordHistoryAsync(user.Id, user.PasswordHash, cancellationToken);
        await RevokeActiveTokensAsync(user.Id, DateTimeOffset.UtcNow, cancellationToken);
        ClearRefreshCookie();
        Response.Headers.CacheControl = "no-store";
        return Ok(new MessageResponse("Your password has been changed. Sign in again with your new password."));
    }

    private async Task<ApplicationUser?> GetCurrentUserAsync()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(rawId, out var userId) ? await userManager.FindByIdAsync(userId.ToString()) : null;
    }

    private IActionResult IdentityFailure(IdentityResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem(ModelState);
    }

    private async Task<IActionResult> CreateSessionAsync(ApplicationUser user, bool rememberMe = false)
    {
        var now = DateTimeOffset.UtcNow;
        var rawToken = TokenService.CreateRefreshToken();
        var refreshDays = rememberMe ? jwtOptions.Value.RememberMeRefreshDays : jwtOptions.Value.RefreshTokenDays;
        dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FamilyId = Guid.NewGuid(),
            TokenHash = TokenService.HashRefreshToken(rawToken),
            IsPersistent = rememberMe,
            DeviceLabel = Request.Headers.UserAgent.ToString() is { Length: > 0 } agent
                ? (agent.Length > 120 ? agent[..120] : agent) : null,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString() is { Length: > 0 } ua
                ? (ua.Length > 512 ? ua[..512] : ua) : null,
            LastUsedAtUtc = now,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(refreshDays)
        });
        await dbContext.SaveChangesAsync();
        SetRefreshCookie(rawToken, now.AddDays(refreshDays));
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";

        return Ok(new AuthResponse(await tokenService.CreateAccessTokenAsync(user),
            await CreateUserResponseAsync(user)));
    }

    private async Task<UserResponse> CreateUserResponseAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var permissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var roleName in roles)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null) continue;
            var claims = await roleManager.GetClaimsAsync(role);
            permissions.UnionWith(claims
                .Where(claim => claim.Type == PermissionCatalog.ClaimType)
                .Select(claim => claim.Value));
        }

        return new UserResponse(user.Id, user.Email!, user.FirstName, user.LastName,
            roles.ToArray(), permissions.Order(StringComparer.Ordinal).ToArray());
    }

    private async Task AddPasswordHistoryAsync(Guid userId, string? passwordHash, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) return;
        dbContext.PasswordHistories.Add(new PasswordHistory
        {
            Id = Guid.NewGuid(), UserId = userId, PasswordHash = passwordHash,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        var obsolete = await dbContext.PasswordHistories.Where(history => history.UserId == userId)
            .OrderByDescending(history => history.CreatedAtUtc).Skip(5).ToListAsync(cancellationToken);
        dbContext.PasswordHistories.RemoveRange(obsolete);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task RevokeTokenFamilyAsync(Guid userId, Guid familyId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var familyTokens = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.FamilyId == familyId
                && token.RevokedAtUtc == null && token.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var token in familyTokens)
        {
            token.RevokedAtUtc = now;
        }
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

    private IActionResult EmailDeliveryUnavailable() => StatusCode(StatusCodes.Status503ServiceUnavailable,
        new ProblemDetails { Status = StatusCodes.Status503ServiceUnavailable, Title = "Email delivery is not configured." });

    private string BuildClientUrl(string path, string email, string token) =>
        $"{emailOptions.Value.ClientBaseUrl.TrimEnd('/')}/{path}#email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

    private static string CreateAccountEmailBody(string firstName, string message, string action, string url) =>
        $"<p>Hello {HtmlEncoder.Default.Encode(firstName)},</p><p>{HtmlEncoder.Default.Encode(message)}</p><p><a href=\"{HtmlEncoder.Default.Encode(url)}\">{HtmlEncoder.Default.Encode(action)}</a></p><p>If you did not request this, you can ignore this email.</p>";

    private void SetRefreshCookie(string token, DateTimeOffset expiresAt) =>
        Response.Cookies.Append(RefreshCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = !env.IsDevelopment(),
            SameSite = env.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.Strict,
            Path = "/api/v1/auth",
            Expires = expiresAt
        });

    private void ClearRefreshCookie() =>
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = !env.IsDevelopment(),
            SameSite = env.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.Strict,
            Path = "/api/v1/auth"
        });

    public sealed record RegisterRequest(
        [Required, StringLength(100, MinimumLength = 1)] string FirstName,
        [Required, StringLength(100, MinimumLength = 1)] string LastName,
        [Required, EmailAddress, StringLength(256)] string Email,
        [Phone, StringLength(40, MinimumLength = 7)] string? PhoneNumber,
        [StringLength(120)] string? Country,
        [StringLength(120)] string? TimeZone,
        [StringLength(40)] string? PreferredLanguage,
        [Required, StringLength(128, MinimumLength = 12)] string Password,
        [Required, StringLength(128, MinimumLength = 12)] string ConfirmPassword,
        bool TermsAccepted);

    public sealed record LoginRequest([Required, EmailAddress, StringLength(256)] string Email,
        [Required] string Password, bool RememberMe);

    public sealed record MfaLoginRequest(
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required] string Password,
        [Required, StringLength(64, MinimumLength = 6)] string Code,
        bool RememberMe);

    public sealed record MfaLoginChallengeResponse(bool RequiresTwoFactor);

    public sealed record EmailRequest([Required, EmailAddress, StringLength(256)] string Email);

    public sealed record ProfileRequest(
        [Required, StringLength(100, MinimumLength = 1)] string FirstName,
        [Required, StringLength(100, MinimumLength = 1)] string LastName,
        [StringLength(100)] string? PreferredDisplayName = null,
        [StringLength(32)] string? PhoneNumber = null,
        [StringLength(100)] string? Country = null,
        [StringLength(100)] string? City = null);

    public sealed record ChangePasswordRequest(
        [Required] string CurrentPassword,
        [Required, StringLength(128, MinimumLength = 12)] string NewPassword);

    public sealed record ConfirmEmailRequest(
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, StringLength(4096, MinimumLength = 1)] string Token);

    public sealed record ResetPasswordRequest(
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, StringLength(4096, MinimumLength = 1)] string Token,
        [Required, StringLength(128, MinimumLength = 12)] string NewPassword,
        [Required, StringLength(128, MinimumLength = 12)] string ConfirmPassword);

    public sealed record MessageResponse(string Message);

    public sealed record AuthResponse(string AccessToken, UserResponse User);

    public sealed record UserResponse(Guid Id, string Email, string FirstName, string LastName,
        IReadOnlyCollection<string> Roles, IReadOnlyCollection<string> Permissions);
}
