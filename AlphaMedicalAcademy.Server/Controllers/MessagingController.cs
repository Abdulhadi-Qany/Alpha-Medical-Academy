using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/messaging")]
[Authorize]
public sealed class MessagingController(MessagingService messaging) : ControllerBase
{
    [HttpGet("conversations")]
    public async Task<IActionResult> Conversations([FromQuery] bool archived = false, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Page must be positive and pageSize must be between 1 and 50." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await messaging.ListConversationsAsync(BuildActor(userId), archived, search, page, pageSize, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpPost("conversations")]
    public async Task<IActionResult> CreateConversation([FromBody] CreateConversationRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var kind = ConversationKind.Direct;
        if (!string.IsNullOrWhiteSpace(request.Kind) && !Enum.TryParse(request.Kind, ignoreCase: true, out kind))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown conversation kind." });
        try
        {
            var detail = await messaging.CreateConversationAsync(BuildActor(userId),
                new CreateConversationInput(request.RecipientUserId, request.Subject, kind, request.CourseId), cancellationToken);
            return CreatedAtAction(nameof(GetConversation), new { id = detail.Id }, detail);
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpGet("conversations/{id:guid}")]
    public async Task<IActionResult> GetConversation(Guid id, [FromQuery] int pageSize = 50, [FromQuery] DateTimeOffset? before = null,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Status = 400, Title = "pageSize must be between 1 and 100." });
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var detail = await messaging.GetConversationAsync(BuildActor(userId), id, pageSize, before, cancellationToken);
            Response.Headers.CacheControl = "no-store";
            return Ok(detail);
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpPost("conversations/{id:guid}/messages")]
    public async Task<IActionResult> Send(Guid id, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var view = await messaging.SendMessageAsync(BuildActor(userId), id,
                new SendMessageInput(request.Body, MapAttachments(request.Attachments)), cancellationToken);
            return Ok(view);
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpPut("conversations/{id:guid}/messages/{messageId:guid}")]
    public async Task<IActionResult> Edit(Guid id, Guid messageId, [FromBody] EditMessageRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            return Ok(await messaging.EditMessageAsync(BuildActor(userId), id, messageId, new EditMessageInput(request.Body), cancellationToken));
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpDelete("conversations/{id:guid}/messages/{messageId:guid}")]
    public async Task<IActionResult> Retract(Guid id, Guid messageId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            await messaging.RetractMessageAsync(BuildActor(userId), id, messageId, cancellationToken);
            return NoContent();
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpPost("conversations/{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            await messaging.MarkReadAsync(BuildActor(userId), id, cancellationToken);
            return NoContent();
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpPost("conversations/{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, [FromBody] ArchiveRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            await messaging.SetArchivedAsync(BuildActor(userId), id, request.Archived, cancellationToken);
            return NoContent();
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await messaging.UnreadCountAsync(BuildActor(userId), cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpPost("users/{userId:guid}/block")]
    public async Task<IActionResult> Block(Guid userId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorId)) return Unauthorized();
        try
        {
            await messaging.BlockAsync(BuildActor(actorId), userId, cancellationToken);
            return NoContent();
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpDelete("users/{userId:guid}/block")]
    public async Task<IActionResult> Unblock(Guid userId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorId)) return Unauthorized();
        try
        {
            await messaging.UnblockAsync(BuildActor(actorId), userId, cancellationToken);
            return NoContent();
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    [HttpGet("blocks")]
    public async Task<IActionResult> Blocks(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var blocks = await messaging.ListBlocksAsync(BuildActor(userId), cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(blocks);
    }

    [HttpPost("conversations/{id:guid}/report")]
    public async Task<IActionResult> Report(Guid id, [FromBody] ReportMessageRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!Enum.TryParse<MessageReportReason>(request.Reason, ignoreCase: true, out var reason))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown report reason." });
        try
        {
            await messaging.ReportAsync(BuildActor(userId), id, request.MessageId, reason, request.Details, cancellationToken);
            return NoContent();
        }
        catch (MessagingException exception) { return Map(exception); }
    }

    private MessagingActor BuildActor(Guid userId)
    {
        var canManage = User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.For("messaging", "manage")[0]);
        var display = $"{User.FindFirstValue("given_name") ?? string.Empty} {User.FindFirstValue("family_name") ?? string.Empty}".Trim();
        if (string.IsNullOrWhiteSpace(display)) display = "Member";
        return new MessagingActor(userId, canManage, display);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private IActionResult Map(MessagingException exception) =>
        new ObjectResult(new ProblemDetails { Status = exception.Status, Title = exception.Title }) { StatusCode = exception.Status };

    private static IReadOnlyList<MessageAttachmentInput>? MapAttachments(List<AttachmentRequest>? attachments) =>
        attachments?.Select(a => new MessageAttachmentInput(a.FileName, a.ContentType, a.DataUrl)).ToList();

    public sealed record AttachmentRequest([Required] string FileName, [Required] string ContentType, [Required] string DataUrl);
    public sealed record CreateConversationRequest(Guid RecipientUserId, string? Subject, string? Kind, Guid? CourseId);
    public sealed record SendMessageRequest(string? Body, List<AttachmentRequest>? Attachments);
    public sealed record EditMessageRequest([Required] string Body);
    public sealed record ArchiveRequest(bool Archived);
    public sealed record ReportMessageRequest(Guid? MessageId, [Required] string Reason, string? Details);
}