using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/instructor-applications")]
[Authorize(Policy = "instructor-applications.view")]
public sealed class AdminInstructorApplicationsController(InstructorApplicationService applications) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] InstructorApplicationStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var filter = new InstructorApplicationListFilter(status, search, page, pageSize);
        var items = await applications.ListAsync(filter, cancellationToken);
        var total = await applications.CountAsync(filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var application = await applications.GetByIdAsync(id, cancellationToken);
        return application is null ? NotFound() : Ok(application);
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = "instructor-applications.manage")]
    public async Task<IActionResult> Review(Guid id, [FromBody] InstructorApplicationReviewInput input, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out var reviewerId))
            return Unauthorized();
        try
        {
            var application = await applications.ReviewAsync(id, reviewerId, input, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/assign-reviewer")]
    [Authorize(Policy = "instructor-applications.manage")]
    public async Task<IActionResult> AssignReviewer(Guid id, [FromBody] AssignReviewerRequest input, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Unauthorized();
        try
        {
            var application = await applications.AssignReviewerAsync(id, input.ReviewerUserId, actorId, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/start-review")]
    [Authorize(Policy = "instructor-applications.manage")]
    public async Task<IActionResult> StartReview(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out var reviewerId))
            return Unauthorized();
        try
        {
            var application = await applications.StartReviewAsync(id, reviewerId, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/request-information")]
    [Authorize(Policy = "instructor-applications.manage")]
    public async Task<IActionResult> RequestInformation(Guid id, [FromBody] RequestInformationInput input, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out var reviewerId))
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(input.Message))
            return BadRequest(new ProblemDetails { Status = 400, Title = "A clear correction request is required." });
        try
        {
            var application = await applications.RequestResubmissionAsync(id, reviewerId, input.Message, input.RequestedChangesJson, cancellationToken);
            return Ok(application);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/credentials/{credentialId:guid}/verify")]
    [Authorize(Policy = "instructor-applications.manage")]
    public async Task<IActionResult> VerifyCredential(Guid id, Guid credentialId, [FromBody] InstructorCredentialVerificationInput input, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out var reviewerId))
            return Unauthorized();
        try
        {
            var credential = await applications.VerifyCredentialAsync(id, credentialId, reviewerId, input, cancellationToken);
            return Ok(credential);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = "instructor-applications.view")]
    public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
    {
        var application = await applications.GetByIdAsync(id, cancellationToken);
        return application is null ? NotFound() : Ok(application.ReviewActions.OrderByDescending(a => a.CreatedAtUtc));
    }
}

public sealed record AssignReviewerRequest(Guid ReviewerUserId);
public sealed record RequestInformationInput(string Message, string? RequestedChangesJson);
