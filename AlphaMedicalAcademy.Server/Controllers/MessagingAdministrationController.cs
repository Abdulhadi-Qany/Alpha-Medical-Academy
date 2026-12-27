using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/messaging")]
[Authorize(Policy = "messaging.manage")]
public sealed class MessagingAdministrationController(MessagingAdministrationService administration) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var result = await administration.GetSummaryAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpGet("conversations")]
    public async Task<IActionResult> Conversations([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Page must be positive and pageSize must be between 1 and 50." });
        var result = await administration.ListConversationsAsync(search, page, pageSize, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics(CancellationToken cancellationToken)
    {
        var result = await administration.GetAnalyticsAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? status, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out _))
            return Unauthorized();
        MessageReportStatus? parsed = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<MessageReportStatus>(status, ignoreCase: true, out var value)) parsed = value;
        var data = await administration.ExportReportsAsync(parsed, cancellationToken);
        return File(data, "text/csv", $"messaging-reports-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Page must be positive and pageSize must be between 1 and 50." });

        MessageReportStatus? parsed = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<MessageReportStatus>(status, ignoreCase: true, out var value))
                return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown report status." });
            parsed = value;
        }

        var result = await administration.ListReportsAsync(parsed, page, pageSize, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpPost("reports/{reportId:guid}/review")]
    public async Task<IActionResult> Review(Guid reportId, [FromBody] ReviewReportRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var moderatorId))
            return Unauthorized();
        if (!Enum.TryParse<MessageReportStatus>(request.Status, ignoreCase: true, out var status))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown review status." });
        try
        {
            await administration.ReviewReportAsync(moderatorId, reportId, status, request.Notes, cancellationToken);
            return NoContent();
        }
        catch (MessagingException exception)
        {
            return new ObjectResult(new ProblemDetails { Status = exception.Status, Title = exception.Title }) { StatusCode = exception.Status };
        }
    }

    public sealed record ReviewReportRequest([Required] string Status, string? Notes);
}