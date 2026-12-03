using System.Security.Claims;
using AlphaMedicalAcademy.Server.Common;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/demo-notes")]
[Authorize]
public sealed class DemoNotesController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;

    public DemoNotesController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PaginatedApiResponse<DemoNoteResponse>>>> GetNotes(
        [FromQuery] PaginationRequest request,
        CancellationToken cancellationToken)
    {
        request.Validate();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var ownerId))
        {
            return Unauthorized();
        }

        var query = _dbContext.DemoNotes
            .Where(n => n.OwnerId == ownerId)
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.UpdatedAtUtc);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .ApplyPagination(request)
            .Select(n => DemoNoteResponse.FromEntity(n))
            .ToListAsync(cancellationToken);

        var response = PaginatedApiResponse<DemoNoteResponse>.Create(items, totalCount, request.Page, request.PageSize, HttpContext.TraceIdentifier);
        return Ok(ApiResponse<PaginatedApiResponse<DemoNoteResponse>>.Success(response, HttpContext.TraceIdentifier));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<DemoNoteResponse>>> GetNote(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var ownerId))
        {
            return Unauthorized();
        }

        var note = await _dbContext.DemoNotes
            .Where(n => n.Id == id && n.OwnerId == ownerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (note is null)
        {
            return NotFound(ApiResponse<DemoNoteResponse>.Error("Note not found", 404, HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<DemoNoteResponse>.Success(DemoNoteResponse.FromEntity(note), HttpContext.TraceIdentifier));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<DemoNoteResponse>>> CreateNote(
        [FromBody] CreateDemoNoteRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var ownerId))
        {
            return Unauthorized();
        }

        var note = new DemoNote
        {
            Title = request.Title,
            Content = request.Content,
            Tags = request.Tags,
            OwnerId = ownerId,
        };

        _dbContext.DemoNotes.Add(note);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetNote), new { id = note.Id },
            ApiResponse<DemoNoteResponse>.Success(DemoNoteResponse.FromEntity(note), HttpContext.TraceIdentifier));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<DemoNoteResponse>>> UpdateNote(
        Guid id,
        [FromBody] UpdateDemoNoteRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var ownerId))
        {
            return Unauthorized();
        }

        var note = await _dbContext.DemoNotes
            .Where(n => n.Id == id && n.OwnerId == ownerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (note is null)
        {
            return NotFound(ApiResponse<DemoNoteResponse>.Error("Note not found", 404, HttpContext.TraceIdentifier));
        }

        if (request.Title is not null) note.Title = request.Title;
        if (request.Content is not null) note.Content = request.Content;
        if (request.Tags is not null) note.Tags = request.Tags;
        if (request.IsPinned.HasValue) note.IsPinned = request.IsPinned.Value;
        note.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<DemoNoteResponse>.Success(DemoNoteResponse.FromEntity(note), HttpContext.TraceIdentifier));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteNote(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var ownerId))
        {
            return Unauthorized();
        }

        var note = await _dbContext.DemoNotes
            .Where(n => n.Id == id && n.OwnerId == ownerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (note is null)
        {
            return NotFound(ApiResponse<object>.Error("Note not found", 404, HttpContext.TraceIdentifier));
        }

        _dbContext.DemoNotes.Remove(note);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object>.Success(new { deleted = true }, HttpContext.TraceIdentifier));
    }
}