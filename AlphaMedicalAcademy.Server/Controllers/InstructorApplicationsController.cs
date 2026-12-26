using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Services.Storage;
using AlphaMedicalAcademy.Server.Services.Instructor;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor-applications")]
public sealed class InstructorApplicationsController(ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager, IEmailSender emailSender,
    Microsoft.Extensions.Options.IOptions<EmailDeliveryOptions> emailOptions,
    InstructorApplicationService applications,
    IStorageProvider storageProvider) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Apply(InstructorApplicationRequest request, CancellationToken cancellationToken)
    {
        if (!await AntiforgeryHelper.IsValidAsync(HttpContext)) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "The security token is missing or invalid." });
        if (await userManager.FindByEmailAsync(request.Email.Trim()) is not null)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "An account already exists for that email address. Sign in before applying." });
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
            CredentialsSummary = request.CredentialsSummary.Trim(),
            ApplicationReference = $"IMA-{Guid.NewGuid():N}".ToUpperInvariant()[..16],
            Status = InstructorApplicationStatus.Submitted,
            SubmittedAtUtc = DateTimeOffset.UtcNow,
            ReviewStage = "Submitted for initial review",
            RevisionNumber = 1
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

    [HttpPut("draft")]
    [Authorize]
    public async Task<IActionResult> SaveDraft([FromBody] InstructorApplicationDraftInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var application = await applications.SaveDraftAsync(userId, input, cancellationToken);
        return Ok(application);
    }

    [HttpGet("my-application")]
    [Authorize]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var application = await applications.GetMineAsync(userId, cancellationToken);
        return application is null ? NotFound() : Ok(application);
    }

    [HttpPost("{applicationId:guid}/submit")]
    [Authorize]
    public async Task<IActionResult> Submit(Guid applicationId, [FromBody] InstructorApplicationSubmitInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var owned = await dbContext.InstructorApplications
            .AnyAsync(a => a.Id == applicationId && a.UserId == userId, cancellationToken);
        if (!owned) return NotFound();
        try
        {
            var application = await applications.SubmitAsync(userId, input, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("{applicationId:guid}/status")]
    [Authorize]
    public async Task<IActionResult> Status(Guid applicationId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var application = await dbContext.InstructorApplications
            .AsNoTracking()
            .Include(a => a.ReviewActions)
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId, cancellationToken);
        if (application is null) return NotFound();
        return Ok(new
        {
            application.Id,
            application.ApplicationReference,
            application.Status,
            application.ReviewStage,
            application.SubmittedAtUtc,
            application.ResubmittedAtUtc,
            application.UpdatedAtUtc,
            ApplicationHistory = application.ReviewActions
                .Where(action => action.VisibleToApplicant)
                .OrderByDescending(action => action.CreatedAtUtc)
                .Select(action => new { action.Id, action.ActionType, action.Message, action.Target, action.CreatedAtUtc }),
            Documents = application.Documents
                .OrderByDescending(document => document.UploadedAtUtc)
                .Select(document => new { document.Id, document.DocumentType, document.DisplayName, document.Status, document.UploadedAtUtc })
        });
    }

    [HttpPost("{applicationId:guid}/resubmit")]
    [Authorize]
    public async Task<IActionResult> Resubmit(Guid applicationId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var application = await applications.ResubmitAsync(userId, applicationId, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{applicationId:guid}/withdraw")]
    [Authorize]
    public async Task<IActionResult> Withdraw(Guid applicationId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var application = await applications.WithdrawAsync(userId, applicationId, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{applicationId:guid}/documents")]
    [Authorize]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> UploadDocument(
        Guid applicationId,
        [FromForm] string documentType,
        [FromForm] string displayName,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (file is null || file.Length == 0) return BadRequest(new ProblemDetails { Status = 400, Title = "A document file is required." });
        if (file.Length > 20 * 1024 * 1024) return BadRequest(new ProblemDetails { Status = 400, Title = "The document exceeds the 20 MB limit." });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
        var allowedMimeTypes = new[] { "application/pdf", "image/jpeg", "image/png" };
        if (!allowedExtensions.Contains(extension) || !allowedMimeTypes.Contains(file.ContentType.ToLowerInvariant()))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Only PDF, JPG, JPEG and PNG documents are allowed." });
        if (await dbContext.InstructorApplications.AnyAsync(a => a.Id == applicationId && a.UserId == userId, cancellationToken) == false)
            return NotFound();

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        if (!LooksLikeAllowedDocument(buffer, extension))
            return BadRequest(new ProblemDetails { Status = 400, Title = "The uploaded file content does not match its declared format." });

        var safeExtension = extension;
        var storageKey = $"private/instructor-applications/{applicationId:N}/{Guid.NewGuid():N}{safeExtension}";
        UploadResult upload;
        try
        {
            buffer.Position = 0;
            upload = await storageProvider.UploadAsync(buffer, storageKey, file.ContentType, file.FileName, cancellationToken);
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ProblemDetails { Status = 500, Title = "The document could not be stored securely." });
        }

        try
        {
            var document = await applications.AddDocumentAsync(applicationId, userId,
                new InstructorApplicationDocumentInput(documentType, displayName, file.FileName, upload.StorageKey,
                    file.ContentType.ToLowerInvariant(), upload.FileSizeBytes), cancellationToken);
            return Ok(document);
        }
        catch (InvalidOperationException exception)
        {
            await storageProvider.DeleteAsync(upload.StorageKey, cancellationToken);
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpDelete("{applicationId:guid}/documents/{documentId:guid}")]
    [Authorize]
    public async Task<IActionResult> DeleteDocument(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var application = await dbContext.InstructorApplications
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId, cancellationToken);
        if (application is null) return NotFound();
        if (application.Status is InstructorApplicationStatus.Submitted or
            InstructorApplicationStatus.UnderInitialReview or
            InstructorApplicationStatus.UnderCredentialVerification or
            InstructorApplicationStatus.UnderReview)
            return Conflict(new ProblemDetails { Status = 409, Title = "Submitted documents can only be replaced after a correction request." });

        var document = application.Documents.FirstOrDefault(d => d.Id == documentId);
        if (document is null) return NotFound();
        await storageProvider.DeleteAsync(document.StorageKey, cancellationToken);
        dbContext.InstructorApplicationDocuments.Remove(document);
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("{applicationId:guid}/documents/{documentId:guid}/download")]
    [Authorize]
    public async Task<IActionResult> DownloadDocument(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var canReview = User.IsInRole("AcademicManager") || User.IsInRole("SuperAdministrator") ||
            User.IsInRole("Administrator") || User.HasClaim("permission", "instructor-applications.view");

        var application = await dbContext.InstructorApplications
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken);
        if (application is null) return NotFound();
        if (application.UserId != userId && !canReview) return Forbid();

        var document = application.Documents.FirstOrDefault(d => d.Id == documentId);
        if (document is null) return NotFound();
        var download = await storageProvider.DownloadAsync(document.StorageKey, cancellationToken);
        if (download is null) return NotFound();
        return File(download.Content, document.ContentType, document.OriginalFileName);
    }

    private static bool LooksLikeAllowedDocument(Stream stream, string extension)
    {
        Span<byte> header = stackalloc byte[8];
        stream.Read(header);
        if (extension == ".pdf")
            return header.Length >= 4 && header[0] == 0x25 && header[1] == 0x50 &&
                   header[2] == 0x44 && header[3] == 0x46;
        if (extension is ".jpg" or ".jpeg")
            return header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        if (extension == ".png")
            return header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 &&
                   header[2] == 0x4E && header[3] == 0x47 && header[4] == 0x0D &&
                   header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
        return false;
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
