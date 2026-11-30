using System.ComponentModel.DataAnnotations;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Community;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/community")]
[Authorize]
public sealed class CommunityController(
    ForumService forum,
    ForumModerationService moderation) : ControllerBase
{
    [HttpGet("categories")]
    public IActionResult Categories() => Ok(ForumService.GetCategories());

    [HttpGet("tags")]
    public async Task<IActionResult> Tags(CancellationToken cancellationToken)
    {
        var tags = await forum.GetTagsAsync(cancellationToken);
        return Ok(tags);
    }

    [HttpGet("discussions")]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] Guid? courseId,
        [FromQuery] string? tag,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || page > int.MaxValue / pageSize)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Page must be positive and pageSize must be between 1 and 50." });
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();

        DiscussionCategory? parsed = null;
        if (!string.IsNullOrWhiteSpace(category) && !ForumControllerHelpers.TryParseEnum<DiscussionCategory>(category, out var cat))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Unknown discussion category." });
        if (ForumControllerHelpers.TryParseEnum<DiscussionCategory>(category, out var parsedCat)) parsed = parsedCat;

        var actor = ForumControllerHelpers.BuildActor(User, userId);
        var result = await forum.ListAsync(actor, search, parsed, courseId, tag, sort, page, pageSize, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(result);
    }

    [HttpGet("discussions/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            var detail = await forum.GetAsync(actor, id, cancellationToken);
            Response.Headers.CacheControl = "no-store";
            return Ok(detail);
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions")]
    public async Task<IActionResult> Create([FromBody] CreateDiscussionRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!ForumControllerHelpers.TryParseEnum<DiscussionCategory>(request.Category, out var category))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Unknown discussion category." });

        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            var input = new CreateDiscussionInput(request.Title, request.Body, category, request.CourseId, request.LessonId,
                request.Tags, MapAttachments(request.Attachments));
            var detail = await forum.CreateAsync(actor, input, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = detail.Id }, detail);
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPut("discussions/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDiscussionRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            var detail = await forum.UpdateAsync(actor, id, new UpdateDiscussionInput(request.Title, request.Body, request.Tags), cancellationToken);
            return Ok(detail);
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpDelete("discussions/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            await forum.DeleteAsync(actor, id, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/replies")]
    public async Task<IActionResult> AddReply(Guid id, [FromBody] AddReplyRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            var reply = await forum.AddReplyAsync(actor, id, new AddReplyInput(request.Body, request.ParentReplyId, MapAttachments(request.Attachments)), cancellationToken);
            return Ok(reply);
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPut("discussions/{id:guid}/replies/{replyId:guid}")]
    public async Task<IActionResult> UpdateReply(Guid id, Guid replyId, [FromBody] UpdateReplyRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            return Ok(await forum.UpdateReplyAsync(actor, id, replyId, new UpdateReplyInput(request.Body), cancellationToken));
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpDelete("discussions/{id:guid}/replies/{replyId:guid}")]
    public async Task<IActionResult> DeleteReply(Guid id, Guid replyId, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            await forum.DeleteReplyAsync(actor, id, replyId, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/vote")]
    public async Task<IActionResult> VoteDiscussion(Guid id, [FromBody] VoteRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            return Ok(await forum.VoteDiscussionAsync(actor, id, request.Value, cancellationToken));
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/replies/{replyId:guid}/vote")]
    public async Task<IActionResult> VoteReply(Guid id, Guid replyId, [FromBody] VoteRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            return Ok(await forum.VoteReplyAsync(actor, id, replyId, request.Value, cancellationToken));
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/pin")]
    public async Task<IActionResult> Pin(Guid id, [FromBody] PinRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            await forum.SetPinAsync(actor, id, request.Pinned, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/lock")]
    public async Task<IActionResult> Lock(Guid id, [FromBody] LockRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            await forum.SetLockAsync(actor, id, request.Locked, cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/answer")]
    public async Task<IActionResult> Answer(Guid id, [FromBody] AnswerRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            return Ok(await forum.MarkAnswerAsync(actor, id, request.ReplyId, cancellationToken));
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/report")]
    public async Task<IActionResult> Report(Guid id, [FromBody] ReportRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!ForumControllerHelpers.TryParseEnum<ReportReason>(request.Reason, out var reason))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Unknown report reason." });
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            await forum.ReportAsync(actor, id, new ReportInput(reason, request.Details), cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpPost("discussions/{id:guid}/replies/{replyId:guid}/report")]
    public async Task<IActionResult> ReportReply(Guid id, Guid replyId, [FromBody] ReportRequest request, CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        if (!ForumControllerHelpers.TryParseEnum<ReportReason>(request.Reason, out var reason))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Unknown report reason." });
        var actor = ForumControllerHelpers.BuildActor(User, userId);
        try
        {
            await forum.ReportReplyAsync(actor, id, replyId, new ReportInput(reason, request.Details), cancellationToken);
            return NoContent();
        }
        catch (Exception exception) when (exception is ForumException)
        {
            return ForumControllerHelpers.MapException(exception);
        }
    }

    [HttpGet("my-suspension")]
    public async Task<IActionResult> MySuspension(CancellationToken cancellationToken)
    {
        if (!ForumControllerHelpers.TryGetUserId(User, out var userId)) return Unauthorized();
        var suspension = await moderation.GetMySuspensionAsync(userId, cancellationToken);
        return Ok(suspension);
    }

    private static IReadOnlyList<AttachmentInput>? MapAttachments(List<AttachmentRequest>? attachments) =>
        attachments?.Select(a => new AttachmentInput(a.FileName, a.ContentType, a.DataUrl)).ToList();

    public sealed record AttachmentRequest([Required] string FileName, [Required] string ContentType, [Required] string DataUrl);
    public sealed record CreateDiscussionRequest([Required] string Title, [Required] string Body, [Required] string Category,
        Guid? CourseId, Guid? LessonId, string? Tags, List<AttachmentRequest>? Attachments);
    public sealed record UpdateDiscussionRequest([Required] string Title, [Required] string Body, string? Tags);
    public sealed record AddReplyRequest([Required] string Body, Guid? ParentReplyId, List<AttachmentRequest>? Attachments);
    public sealed record UpdateReplyRequest([Required] string Body);
    public sealed record VoteRequest(int Value);
    public sealed record PinRequest(bool Pinned);
    public sealed record LockRequest(bool Locked);
    public sealed record AnswerRequest(Guid? ReplyId);
    public sealed record ReportRequest([Required] string Reason, string? Details);
}