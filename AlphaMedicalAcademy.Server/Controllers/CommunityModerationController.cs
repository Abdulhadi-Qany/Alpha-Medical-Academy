using System.ComponentModel.DataAnnotations;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Community;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/community/moderation")]
[Authorize(Policy = "moderation.manage")]
public sealed class CommunityModerationController(
    ForumModerationService moderation) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var result = await moderation.GetSummaryAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Page must be positive and pageSize must be between 1 and 50." });

        ReportStatus? parsed = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!ForumControllerHelpers.TryParseEnum<ReportStatus>(status, out var value))
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Unknown report status." });
            parsed = value;
        }

        var result = await moderation.ListReportsAsync(parsed, page, pageSize, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpPost("reports/{reportId:guid}/review")]
    public async Task<IActionResult> Review(Guid reportId, [FromBody] ReviewReportRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!ForumControllerHelpers.TryParseEnum<ReportReviewDecision>(request.Decision, out var decision))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Unknown review decision." });

        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            var result = await moderation.ReviewReportAsync(actor, reportId, decision, request.Notes, cancellationToken);
            return Ok(result);
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{discussionId:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid discussionId, [FromBody] ContentStatusRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!ForumControllerHelpers.TryParseEnum<ContentStatus>(request.Status, out var status))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Unknown content status." });

        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            await moderation.SetDiscussionStatusAsync(actor, discussionId, status, request.Reason, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("users/{userId:guid}/warn")]
    public async Task<IActionResult> Warn(Guid userId, [FromBody] WarnRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var actorId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, actorId);
        try
        {
            await moderation.WarnUserAsync(actor, userId, request.Reason, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("users/{userId:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid userId, [FromBody] SuspendRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var actorId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, actorId);
        try
        {
            await moderation.SuspendPostingAsync(actor, userId, request.Reason, request.Until, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("users/{userId:guid}/reinstate")]
    public async Task<IActionResult> Reinstate(Guid userId, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var actorId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, actorId);
        try
        {
            await moderation.ReinstatePostingAsync(actor, userId, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics(CancellationToken cancellationToken)
    {
        var result = await moderation.GetAnalyticsAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? status, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out _)) return Unauthorized();
        ReportStatus? parsed = null;
        if (!string.IsNullOrWhiteSpace(status) && ForumControllerHelpers.TryParseEnum<ReportStatus>(status, out var value)) parsed = value;
        var data = await moderation.ExportReportsAsync(parsed, cancellationToken);
        return File(data, "text/csv", $"community-moderation-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Page must be positive and pageSize must be between 1 and 50." });
        var result = await moderation.GetHistoryAsync(page, pageSize, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    public sealed record ReviewReportRequest([Required] string Decision, string? Notes);
    public sealed record ContentStatusRequest([Required] string Status, string? Reason);
    public sealed record WarnRequest([Required] string Reason);
    public sealed record SuspendRequest([Required] string Reason, DateTimeOffset? Until);
}