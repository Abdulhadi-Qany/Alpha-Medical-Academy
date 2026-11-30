using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AlphaMedicalAcademy.Server.Auth;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor-applications")]
public sealed class InstructorApplicationsController(ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager, IEmailSender emailSender,
    Microsoft.Extensions.Options.IOptions<EmailDeliveryOptions> emailOptions) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Apply(InstructorApplicationRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (await userManager.FindByEmailAsync(request.Email.Trim()) is not null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "An account already exists for that email address." });
        if (!request.TermsAccepted)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Terms acceptance is required." });
        if (request.Password != request.ConfirmPassword)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "The passwords do not match." });
        if (await dbContext.InstructorApplications.AnyAsync(application => application.Status == InstructorApplicationStatus.Pending
            && application.Email == request.Email.Trim(), cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "A pending instructor application already exists for that email address." });

        var pendingUser = new ApplicationUser
        {
            UserName = request.Email.Trim(), Email = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(), PhoneNumberNormalized = request.PhoneNumber.Trim(),
            FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(),
            TermsAccepted = true, TermsAcceptedAtUtc = DateTimeOffset.UtcNow, IsSuspended = true
        };
        var createResult = await userManager.CreateAsync(pendingUser, request.Password);
        if (!createResult.Succeeded) return IdentityFailure(createResult);
        var studentRole = await userManager.AddToRoleAsync(pendingUser, "Student");
        if (!studentRole.Succeeded) return IdentityFailure(studentRole);
        dbContext.PasswordHistories.Add(new PasswordHistory
        {
            Id = Guid.NewGuid(), UserId = pendingUser.Id, PasswordHash = pendingUser.PasswordHash ?? string.Empty,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });

        if (emailOptions.Value.IsConfigured)
        {
            var confirmationToken = await userManager.GenerateEmailConfirmationTokenAsync(pendingUser);
            var confirmationUrl = $"{emailOptions.Value.ClientBaseUrl.TrimEnd('/')}/confirm-email#email={Uri.EscapeDataString(pendingUser.Email)}&token={Uri.EscapeDataString(confirmationToken)}";
            await emailSender.SendAsync(pendingUser.Email, "Confirm your Alpha Medical Academy instructor account",
                $"<p>Hello {pendingUser.FirstName},</p><p>Your instructor application is pending review.</p><p><a href=\"{confirmationUrl}\">Confirm your email</a></p>", cancellationToken);
        }

        var application = new InstructorApplication
        {
            Id = Guid.NewGuid(), UserId = pendingUser.Id, FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(),
            Email = request.Email.Trim(), PhoneNumber = request.PhoneNumber.Trim(),
            CredentialsSummary = request.CredentialsSummary.Trim(), Status = InstructorApplicationStatus.Pending
        };
        dbContext.InstructorApplications.Add(application);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (emailOptions.Value.IsConfigured)
        {
            await emailSender.SendAsync(application.Email, "Your Alpha Medical Academy instructor application",
                "<p>Thank you for applying to teach at Alpha Medical Academy.</p><p>Your application is pending academic review.</p>", cancellationToken);
        }

        return Accepted(new InstructorApplicationResponse(application.Id, application.Status.ToString(),
            "Your instructor application is pending authorization."));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.CoursesReview)]
    public async Task<IActionResult> GetMineOrReview([FromQuery] InstructorApplicationStatus? status,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Invalid pagination values." });
        var query = dbContext.InstructorApplications.AsNoTracking();
        if (status.HasValue) query = query.Where(application => application.Status == status.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(application => application.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(application => new InstructorApplicationReviewResponse(application.Id, application.FirstName,
                application.LastName, application.Email, application.PhoneNumber, application.CredentialsSummary,
                application.Status.ToString(), application.ReviewNotes, application.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorApplicationPage(items, page, pageSize, total));
    }

    [HttpPost("{applicationId:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.CoursesReview)]
    public async Task<IActionResult> Approve(Guid applicationId, ReviewRequest request, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications.SingleOrDefaultAsync(item => item.Id == applicationId,
            cancellationToken);
        if (application is null) return NotFound();
        if (application.Status != InstructorApplicationStatus.Pending)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This application has already been reviewed." });

        var user = await userManager.FindByEmailAsync(application.Email);
        if (user is null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Create an account before approving this application." });
        if (!await userManager.IsInRoleAsync(user, "Instructor"))
        {
            var roleResult = await userManager.AddToRoleAsync(user, "Instructor");
            if (!roleResult.Succeeded) return IdentityFailure(roleResult);
        }
        application.Status = InstructorApplicationStatus.Approved;
        user.IsSuspended = false;
        user.EmailConfirmed = true;
        await userManager.UpdateAsync(user);
        application.UserId = user.Id;
        application.ReviewNotes = NormalizeOptional(request.ReviewNotes);
        application.ReviewedAtUtc = DateTimeOffset.UtcNow;
        application.ReviewedByUserId = TryGetUserId(out var reviewerId) ? reviewerId : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new InstructorApplicationResponse(application.Id, application.Status.ToString(),
            "The instructor application was approved."));
    }

    [HttpPost("{applicationId:guid}/reject")]
    [Authorize(Policy = PermissionCatalog.CoursesReview)]
    public async Task<IActionResult> Reject(Guid applicationId, ReviewRequest request, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications.SingleOrDefaultAsync(item => item.Id == applicationId,
            cancellationToken);
        if (application is null) return NotFound();
        if (application.Status != InstructorApplicationStatus.Pending)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This application has already been reviewed." });
        application.Status = InstructorApplicationStatus.Rejected;
        application.ReviewNotes = NormalizeOptional(request.ReviewNotes);
        application.ReviewedAtUtc = DateTimeOffset.UtcNow;
        application.ReviewedByUserId = TryGetUserId(out var reviewerId) ? reviewerId : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new InstructorApplicationResponse(application.Id, application.Status.ToString(),
            "The instructor application was rejected."));
    }

    private IActionResult IdentityFailure(IdentityResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem(ModelState);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed record InstructorApplicationRequest(
        [Required, StringLength(100, MinimumLength = 1)] string FirstName,
        [Required, StringLength(100, MinimumLength = 1)] string LastName,
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, Phone, StringLength(40, MinimumLength = 7)] string PhoneNumber,
        [Required, StringLength(5000, MinimumLength = 20)] string CredentialsSummary,
        [Required] bool TermsAccepted,
        [Required, StringLength(128, MinimumLength = 12)] string Password,
        [Required, StringLength(128, MinimumLength = 12)] string ConfirmPassword);

    public sealed record InstructorApplicationResponse(Guid Id, string Status, string Message);
    public sealed record InstructorApplicationReviewResponse(Guid Id, string FirstName, string LastName,
        string Email, string PhoneNumber, string CredentialsSummary, string Status, string? ReviewNotes,
        DateTimeOffset CreatedAtUtc);
    public sealed record InstructorApplicationPage(IReadOnlyCollection<InstructorApplicationReviewResponse> Items,
        int Page, int PageSize, int TotalCount);
    public sealed record ReviewRequest([StringLength(5000)] string? ReviewNotes);
}
