using AlphaMedicalAcademy.Server.Auth;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/v1/profile")]
[Authorize]
[EnableRateLimiting("auth")]
public sealed class ProfileController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ICurrentUserService currentUserService) : ControllerBase
{
    private const string RefreshCookieName = "alpha_refresh";
    private const int MaxImageBytes = 2 * 1024 * 1024;

    [HttpGet]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        Response.Headers.CacheControl = "no-store";
        return Ok(await ToResponseAsync(userManager, user));
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile(ProfileUpdateRequest request, CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        ApplyEditableFields(user, request);
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityFailure(result);
        Response.Headers.CacheControl = "no-store";
        await AuditAsync(user.Id, "ProfileUpdated", user.Email, true, "Profile fields updated by owner.", cancellationToken);
        return Ok(await ToResponseAsync(userManager, user));
    }

    [HttpPost("image")]
    public async Task<IActionResult> UploadImage(ImageRequest request, CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (request is null || string.IsNullOrWhiteSpace(request.ImageDataUrl))
            return BadRequest(new ProblemDetails { Status = 400, Title = "An image is required." });

        var normalized = ValidateImage(request.ImageDataUrl, out var error);
        if (normalized is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = error ?? "The image is invalid." });

        user.ProfileImageUrl = normalized;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityFailure(result);
        await AuditAsync(user.Id, "ProfileImageUpdated", user.Email, true, "Profile image updated.", cancellationToken);
        return Ok(new ImageResponse(normalized));
    }

    [HttpPost("deactivate")]
    public async Task<IActionResult> Deactivate(CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (user.IsDeactivated)
            return Conflict(new ProblemDetails { Status = 409, Title = "This account is already deactivated." });

        user.IsDeactivated = true;
        user.DeactivatedAtUtc = DateTimeOffset.UtcNow;
        user.LifecycleState = AccountLifecycleState.Suspended;
        await userManager.UpdateAsync(user);
        await RevokeActiveTokensAsync(user.Id, cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth"
        });
        await AuditAsync(user.Id, "AccountDeactivated", user.Email, true, "The account owner deactivated the account.", cancellationToken);
        return Ok(new ProfileMessageResponse("Your account has been deactivated. You can request reactivation by contacting the academy."));
    }

    [HttpPost("deletion-request")]
    public async Task<IActionResult> RequestDeletion(CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (user.DeletionRequestedAtUtc is not null)
            return Conflict(new ProblemDetails { Status = 409, Title = "A deletion request is already pending for this account." });

        var now = DateTimeOffset.UtcNow;
        user.DeletionRequestedAtUtc = now;
        user.DeletionScheduledForUtc = now.AddDays(30);
        user.LifecycleState = AccountLifecycleState.DeletionRequested;
        await userManager.UpdateAsync(user);
        await AuditAsync(user.Id, "AccountDeletionRequested", user.Email, true, "The account owner requested account deletion.", cancellationToken);
        return Ok(new ProfileMessageResponse("Your deletion request has been recorded. The account will be scheduled for deletion after the 30-day review period."));
    }

    [HttpPost("cancel-deletion")]
    public async Task<IActionResult> CancelDeletion(CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        if (user.DeletionRequestedAtUtc is null)
            return Conflict(new ProblemDetails { Status = 409, Title = "No deletion request is pending for this account." });

        user.DeletionRequestedAtUtc = null;
        user.DeletionScheduledForUtc = null;
        user.LifecycleState = user.IsDeactivated ? AccountLifecycleState.Suspended : (user.EmailConfirmed ? AccountLifecycleState.Active : AccountLifecycleState.PendingVerification);
        await userManager.UpdateAsync(user);
        await AuditAsync(user.Id, "AccountDeletionCancelled", user.Email, true, "The account owner cancelled the deletion request.", cancellationToken);
        return Ok(new ProfileMessageResponse("Your deletion request has been cancelled."));
    }

    [HttpGet("security-history")]
    public async Task<IActionResult> GetSecurityHistory(CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var events = await dbContext.SecurityAuditEvents.AsNoTracking()
            .Where(audit => audit.UserId == user.Id)
            .OrderByDescending(audit => audit.CreatedAtUtc)
            .Take(50)
            .Select(audit => new SecurityHistoryResponse(audit.EventType, audit.IpAddress, audit.UserAgent,
                audit.Detail, audit.Succeeded, audit.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(events);
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportData(CancellationToken cancellationToken)
    {
        if (!currentUserService.TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        var exportData = new
        {
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.Country,
            user.Address,
            user.DateOfBirth,
            user.Biography,
            user.PreferredLanguage,
            user.TimeZone,
            user.EducationBackground,
            user.Institution,
            user.AcademicLevel,
            user.AreasOfInterest,
            user.SpecializationInterests,
            user.LearningGoals,
            user.ProfessionalBiography,
            user.Qualifications,
            user.Degrees,
            user.TeachingExperience,
            user.MedicalSpecialization,
            user.ProfessionalCredentials,
            user.IntroductoryVideoUrl,
            user.SocialLinksJson,
            user.InstructorVerified,
            user.InstructorVerifiedAtUtc,
            user.InstructorVerificationNotes,
            user.NotificationPreferencesJson,
            user.DashboardPreferencesJson,
            user.PreferredTheme,
            user.ProfileVisibility,
            user.PublicProfileFieldsJson,
            user.LifecycleState,
            user.IsDeactivated,
            user.DeactivatedAtUtc,
            user.DeletionRequestedAtUtc,
            user.DeletionScheduledForUtc,
            user.CreatedAtUtc,
            user.TermsAccepted,
            user.TermsAcceptedAtUtc,
            Roles = await userManager.GetRolesAsync(user),
            SecurityHistory = await dbContext.SecurityAuditEvents.AsNoTracking()
                .Where(audit => audit.UserId == user.Id)
                .OrderByDescending(audit => audit.CreatedAtUtc)
                .Select(audit => new { audit.EventType, audit.IpAddress, audit.UserAgent, audit.Detail, audit.Succeeded, audit.CreatedAtUtc })
                .ToListAsync(cancellationToken),
            Enrollments = await dbContext.Enrollments.AsNoTracking()
                .Where(e => e.StudentUserId == user.Id)
                .Select(e => new { e.CourseId, e.Course.Title, e.Status, e.EnrolledAtUtc, e.CompletedAtUtc, e.Method, e.AmountPaid, e.Currency })
                .ToListAsync(cancellationToken),
            ExportGeneratedAtUtc = DateTimeOffset.UtcNow
        };

        Response.Headers.CacheControl = "no-store";
        await AuditAsync(user.Id, "DataExportRequested", user.Email, true, "Personal data export requested by owner.", cancellationToken);
        return Ok(exportData);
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
        dbContext.SecurityAuditEvents.Add(new SecurityAuditEvent
        {
            Id = Guid.NewGuid(), UserId = userId, EventType = eventType, Email = email,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()[..Math.Min(Request.Headers.UserAgent.ToString().Length, 512)],
            Detail = detail, Succeeded = succeeded, CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private IActionResult IdentityFailure(IdentityResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem(ModelState);
    }

    internal static void ApplyEditableFields(ApplicationUser user, ProfileUpdateRequest request)
    {
        user.FirstName = request.FirstName.Trim();
        user.PreferredDisplayName = Normalize(request.PreferredDisplayName);
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = Normalize(request.PhoneNumber);
        user.PhoneNumberNormalized = NormalizePhone(request.PhoneNumber, request.PhoneCountryCode);
        user.AlternatePhone = Normalize(request.AlternatePhone);
        user.Country = Normalize(request.Country);
        user.State = Normalize(request.State);
        user.City = Normalize(request.City);
        user.PostalCode = Normalize(request.PostalCode);
        user.Address = Normalize(request.Address);
        user.AlternateEmail = Normalize(request.AlternateEmail);
        user.AlternatePhone = Normalize(request.AlternatePhone);
        user.PhoneCountryCode = Normalize(request.PhoneCountryCode);
        user.DateOfBirth = request.DateOfBirth;
        user.Biography = Normalize(request.Biography);
        user.PreferredLanguage = Normalize(request.PreferredLanguage) ?? "en";
        user.TimeZone = Normalize(request.TimeZone);

        user.EducationBackground = Normalize(request.EducationBackground);
        user.Institution = Normalize(request.Institution);
        user.AcademicLevel = Normalize(request.AcademicLevel);
        user.AreasOfInterest = Normalize(request.AreasOfInterest);
        user.SpecializationInterests = Normalize(request.SpecializationInterests);
        user.LearningGoals = Normalize(request.LearningGoals);

        user.ProfessionalBiography = Normalize(request.ProfessionalBiography);
        user.Qualifications = Normalize(request.Qualifications);
        user.Degrees = Normalize(request.Degrees);
        user.TeachingExperience = Normalize(request.TeachingExperience);
        user.MedicalSpecialization = Normalize(request.MedicalSpecialization);
        user.ProfessionalCredentials = Normalize(request.ProfessionalCredentials);
        user.IntroductoryVideoUrl = Normalize(request.IntroductoryVideoUrl);
        user.SocialLinksJson = Normalize(request.SocialLinksJson);

        user.NotificationPreferencesJson = Normalize(request.NotificationPreferencesJson);
        user.PreferredTheme = Normalize(request.PreferredTheme) ?? "system";
        
        user.ProfileVisibility = request.ProfileVisibility;
        user.PublicProfileFieldsJson = Normalize(request.PublicProfileFieldsJson);
    }

    internal static async Task<ProfileResponse> ToResponseAsync(UserManager<ApplicationUser> userManager, ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new ProfileResponse(
            user.Id, user.Email ?? string.Empty, user.FirstName, user.PreferredDisplayName, user.LastName,
            user.ProfileImageUrl, user.PhoneNumber, user.AlternatePhone, user.PhoneCountryCode, user.AlternateEmail, user.Country, user.State, user.City, user.PostalCode, user.Address,
            user.DateOfBirth, user.Biography, user.PreferredLanguage, user.TimeZone,
            user.EducationBackground, user.Institution, user.AcademicLevel,
            user.AreasOfInterest, user.SpecializationInterests, user.LearningGoals,
            user.StudentIdNumber, user.Program, user.Department, user.Cohort,
            user.EnrollmentDate, user.AcademicStatus,
            user.ProfessionalBiography, user.Qualifications, user.Degrees,
            user.TeachingExperience, user.MedicalSpecialization, user.ProfessionalCredentials,
            user.IntroductoryVideoUrl, user.SocialLinksJson,
            user.InstructorVerified, user.InstructorVerifiedAtUtc, user.InstructorVerificationNotes,
            user.NotificationPreferencesJson, user.DashboardPreferencesJson,
            user.PreferredTheme,
            user.IsDeactivated, user.DeactivatedAtUtc,
            user.DeletionRequestedAtUtc, user.DeletionScheduledForUtc,
            user.LifecycleState, user.ProfileVisibility, user.PublicProfileFieldsJson,
            roles.ToArray());
    }

    internal static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static string? NormalizePhone(string? phone, string? countryCode)
    {
        var p = Normalize(phone);
        if (p is null) return null;
        if (p.StartsWith('+')) return p;
        var code = Normalize(countryCode);
        if (code is not null)
        {
            var digits = new string(code.Where(char.IsDigit).ToArray());
            if (digits.Length > 0) return $"+{digits}{p.TrimStart('0')}";
        }
        return p;
    }

    internal static string? ValidateImage(string dataUrl, out string? error)
    {
        error = null;
        const string prefix = "data:";
        if (!dataUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            error = "The image must be a valid data URL.";
            return null;
        }
        var comma = dataUrl.IndexOf(',');
        if (comma < 0)
        {
            error = "The image data is malformed.";
            return null;
        }
        var meta = dataUrl[..comma];
        var base64 = dataUrl[(comma + 1)..];
        var mime = meta.Length > prefix.Length ? meta[prefix.Length..].Split(';')[0].ToLowerInvariant() : string.Empty;
        if (mime is not ("image/png" or "image/jpeg" or "image/webp" or "image/gif"))
        {
            error = "Only PNG, JPEG, WEBP, or GIF images are allowed.";
            return null;
        }
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            error = "The image data is not valid base64.";
            return null;
        }
        if (bytes.Length == 0 || bytes.Length > MaxImageBytes)
        {
            error = "The image must be between 1 byte and 2 MB.";
            return null;
        }
        if (!MatchesSignature(bytes, mime))
        {
            error = "The image content does not match its type.";
            return null;
        }
        return $"data:{mime};base64,{base64}";
    }

    private static bool MatchesSignature(byte[] bytes, string mime)
    {
        static bool StartsWith(byte[] data, params byte[] signature)
        {
            if (data.Length < signature.Length) return false;
            for (var i = 0; i < signature.Length; i++)
                if (data[i] != signature[i]) return false;
            return true;
        }

        return mime switch
        {
            "image/png" => StartsWith(bytes, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
            "image/jpeg" => StartsWith(bytes, 0xFF, 0xD8, 0xFF),
            "image/gif" => StartsWith(bytes, 0x47, 0x49, 0x46, 0x38),
            "image/webp" => StartsWith(bytes, 0x52, 0x49, 0x46, 0x46) && bytes.Length > 12
                && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50,
            _ => false
        };
    }

    public sealed record ProfileUpdateRequest(
        [Required, StringLength(100, MinimumLength = 1)] string FirstName,
        [StringLength(100)] string? PreferredDisplayName,
        [Required, StringLength(100, MinimumLength = 1)] string LastName,
        [Phone, StringLength(40)] string? PhoneNumber,
        [Phone, StringLength(40)] string? AlternatePhone,
        [StringLength(8)] string? PhoneCountryCode,
        [EmailAddress, StringLength(256)] string? AlternateEmail,
        [StringLength(120)] string? Country,
        [StringLength(120)] string? State,
        [StringLength(120)] string? City,
        [StringLength(20)] string? PostalCode,
        [StringLength(500)] string? Address,
        DateTime? DateOfBirth,
        [StringLength(4000)] string? Biography,
        [StringLength(40)] string? PreferredLanguage,
        [StringLength(120)] string? TimeZone,
        [StringLength(2000)] string? EducationBackground,
        [StringLength(300)] string? Institution,
        [StringLength(120)] string? AcademicLevel,
        [StringLength(1000)] string? AreasOfInterest,
        [StringLength(1000)] string? SpecializationInterests,
        [StringLength(2000)] string? LearningGoals,
        [StringLength(4000)] string? ProfessionalBiography,
        [StringLength(2000)] string? Qualifications,
        [StringLength(1000)] string? Degrees,
        [StringLength(1000)] string? TeachingExperience,
        [StringLength(300)] string? MedicalSpecialization,
        [StringLength(2000)] string? ProfessionalCredentials,
        [StringLength(2048)] string? IntroductoryVideoUrl,
        [StringLength(4000)] string? SocialLinksJson,
        [StringLength(4000)] string? NotificationPreferencesJson,
        [StringLength(20)] string? PreferredTheme,
        ProfileVisibility ProfileVisibility,
        [StringLength(4000)] string? PublicProfileFieldsJson);

    public sealed record ImageRequest([Required] string ImageDataUrl);

    public sealed record ImageResponse(string Url);

    public sealed record ProfileMessageResponse(string Message);

    public sealed record SecurityHistoryResponse(string EventType, string? IpAddress, string? UserAgent,
        string? Detail, bool Succeeded, DateTimeOffset CreatedAtUtc);

    public sealed record ProfileResponse(
        Guid Id, string Email, string FirstName, string? PreferredDisplayName, string LastName,
        string? ProfileImageUrl, string? PhoneNumber, string? AlternatePhone, string? PhoneCountryCode, string? AlternateEmail, string? Country, string? State, string? City, string? PostalCode, string? Address,
        DateTime? DateOfBirth, string? Biography, string? PreferredLanguage, string? TimeZone,
        string? EducationBackground, string? Institution, string? AcademicLevel,
        string? AreasOfInterest, string? SpecializationInterests, string? LearningGoals,
        string? StudentIdNumber, string? Program, string? Department, string? Cohort,
        DateTime? EnrollmentDate, string? AcademicStatus,
        string? ProfessionalBiography, string? Qualifications, string? Degrees,
        string? TeachingExperience, string? MedicalSpecialization, string? ProfessionalCredentials,
        string? IntroductoryVideoUrl, string? SocialLinksJson,
        bool InstructorVerified, DateTimeOffset? InstructorVerifiedAtUtc, string? InstructorVerificationNotes,
        string? NotificationPreferencesJson, string? DashboardPreferencesJson,
        string? PreferredTheme,
        bool IsDeactivated, DateTimeOffset? DeactivatedAtUtc,
        DateTimeOffset? DeletionRequestedAtUtc, DateTimeOffset? DeletionScheduledForUtc,
        AccountLifecycleState LifecycleState, ProfileVisibility ProfileVisibility, string? PublicProfileFieldsJson,
        IReadOnlyCollection<string> Roles);
}