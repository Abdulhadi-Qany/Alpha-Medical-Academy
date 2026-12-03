using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/assignments")]
[Authorize]
public sealed class AssignmentAttachmentsController(
    ApplicationDbContext dbContext,
    IWebHostEnvironment env) : ControllerBase
{
    private readonly string _storagePath = Path.Combine(env.ContentRootPath, "App_Data", "assignment-uploads");

    [HttpGet("submissions/{submissionId:guid}/attachments")]
    public async Task<IActionResult> List(Guid submissionId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var submission = await dbContext.AssignmentSubmissions.AsNoTracking()
            .Include(s => s.Assignment).ThenInclude(a => a.Course)
            .Include(s => s.Attachments)
            .SingleOrDefaultAsync(s => s.Id == submissionId, cancellationToken);
        if (submission is null) return NotFound();
        if (!CanAccess(submission, userId)) return Forbid();

        return Ok(submission.Attachments
            .OrderBy(a => a.CreatedAtUtc)
            .Select(a => new AttachmentDto(a.Id, a.FileName, a.ContentType, a.SizeBytes, a.CreatedAtUtc))
            .ToList());
    }

    [HttpPost("submissions/{submissionId:guid}/attachments")]
    [RequestSizeLimit(60 * 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid submissionId, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var submission = await dbContext.AssignmentSubmissions
            .Include(s => s.Assignment)
            .SingleOrDefaultAsync(s => s.Id == submissionId, cancellationToken);
        if (submission is null) return NotFound();
        
        // Check if user can upload to this submission
        var canUpload = submission.StudentUserId == userId;
        if (!canUpload && submission.GroupId.HasValue)
        {
            canUpload = await dbContext.GroupMemberships.AsNoTracking()
                .AnyAsync(m => m.GroupId == submission.GroupId.Value && m.StudentUserId == userId, cancellationToken);
        }
        if (!canUpload) return Forbid();
        
        if (submission.Status is not (AssignmentSubmissionStatus.Draft or AssignmentSubmissionStatus.Submitted or AssignmentSubmissionStatus.Late))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Attachments can only be added to a draft or your own submission." });

        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "No file provided." });

        var maxBytes = Math.Max(1, submission.Assignment.MaxUploadSizeMb) * 1024L * 1024L;
        if (file.Length > maxBytes)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = $"File exceeds the {submission.Assignment.MaxUploadSizeMb} MB limit." });

        var allowedExtensions = ParseAllowedExtensions(submission.Assignment.AllowedFileTypes);
        var extension = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant();
        if (allowedExtensions.Count > 0 && !allowedExtensions.Contains(extension))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = $"File type '.{extension}' is not allowed. Permitted: {string.Join(", ", allowedExtensions)}." });

        Directory.CreateDirectory(_storagePath);
        var storedName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
        var storedPath = Path.Combine(_storagePath, storedName);
        await using (var stream = new FileStream(storedPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var attachment = new AssignmentAttachment
        {
            Id = Guid.NewGuid(),
            SubmissionId = submissionId,
            FileName = Path.GetFileName(file.FileName),
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            SizeBytes = file.Length,
            StoredPath = storedPath,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.AssignmentAttachments.Add(attachment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(List), new { submissionId }, new AttachmentDto(
            attachment.Id, attachment.FileName, attachment.ContentType, attachment.SizeBytes, attachment.CreatedAtUtc));
    }

    [HttpGet("attachments/{attachmentId:guid}/download")]
    public async Task<IActionResult> Download(Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var attachment = await dbContext.AssignmentAttachments.AsNoTracking()
            .Include(a => a.Submission).ThenInclude(s => s.Assignment).ThenInclude(a => a.Course)
            .SingleOrDefaultAsync(a => a.Id == attachmentId, cancellationToken);
        if (attachment is null) return NotFound();
        if (!CanAccess(attachment.Submission, userId)) return Forbid();
        if (!System.IO.File.Exists(attachment.StoredPath))
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "File not found on server." });

        return PhysicalFile(attachment.StoredPath, attachment.ContentType, attachment.FileName, enableRangeProcessing: true);
    }

    [HttpDelete("attachments/{attachmentId:guid}")]
    public async Task<IActionResult> Delete(Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var attachment = await dbContext.AssignmentAttachments
            .Include(a => a.Submission)
            .SingleOrDefaultAsync(a => a.Id == attachmentId, cancellationToken);
        if (attachment is null) return NotFound();
        
        // Allow deletion by attachment uploader (check via submission's student or group membership)
        var canDelete = attachment.Submission.StudentUserId == userId;
        if (!canDelete && attachment.Submission.GroupId.HasValue)
        {
            canDelete = await dbContext.GroupMemberships.AsNoTracking()
                .AnyAsync(m => m.GroupId == attachment.Submission.GroupId.Value && m.StudentUserId == userId, cancellationToken);
        }
        if (!canDelete) return Forbid();

        if (System.IO.File.Exists(attachment.StoredPath))
            System.IO.File.Delete(attachment.StoredPath);
        dbContext.AssignmentAttachments.Remove(attachment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool CanAccess(AssignmentSubmission submission, Guid userId)
    {
        // Direct owner or instructor/admin
        if (submission.StudentUserId == userId) return true;
        if (submission.Assignment.Course.InstructorUserId == userId) return true;
        if (User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)) return true;

        // Group members can access group submission attachments
        if (submission.GroupId.HasValue)
        {
            return dbContext.GroupMemberships.AsNoTracking()
                .Any(m => m.GroupId == submission.GroupId.Value && m.StudentUserId == userId);
        }

        return false;
    }

    private static HashSet<string> ParseAllowedExtensions(string? value)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(value)) return set;
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            set.Add(part.TrimStart('.').ToLowerInvariant());
        return set;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record AttachmentDto(Guid Id, string FileName, string ContentType, long SizeBytes, DateTimeOffset CreatedAtUtc);
}