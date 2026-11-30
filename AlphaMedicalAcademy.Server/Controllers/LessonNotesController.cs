using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/lessons/{lessonId:guid}/notes")]
[Authorize]
public sealed class LessonNotesController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IEnrollmentAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetNotes(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId)
        {
            if (!await access.IsEntitledAsync(userId, lesson.Section.CourseId, cancellationToken)) return Forbid();
        }

        var note = await dbContext.LessonNotes.AsNoTracking()
            .FirstOrDefaultAsync(n => n.StudentUserId == userId && n.LessonId == lessonId, cancellationToken);

        return Ok(new NoteResponse(note?.Id, note?.Content, note?.PositionSeconds,
            note?.UpdatedAtUtc));
    }

    [HttpPost]
    public async Task<IActionResult> SaveNote(Guid lessonId, SaveNoteRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found" });

        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && lesson.Section.Course.InstructorUserId != userId)
        {
            if (!await access.IsEntitledAsync(userId, lesson.Section.CourseId, cancellationToken)) return Forbid();
        }

        var note = await dbContext.LessonNotes
            .FirstOrDefaultAsync(n => n.StudentUserId == userId && n.LessonId == lessonId, cancellationToken);

        if (note is null)
        {
            note = new LessonNote
            {
                Id = Guid.NewGuid(),
                StudentUserId = userId,
                LessonId = lessonId,
                Content = request.Content.Trim(),
                PositionSeconds = request.PositionSeconds,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.LessonNotes.Add(note);
        }
        else
        {
            note.Content = request.Content.Trim();
            note.PositionSeconds = request.PositionSeconds;
            note.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new NoteResponse(note.Id, note.Content, note.PositionSeconds, note.UpdatedAtUtc));
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteNote(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var userId)) return Unauthorized();

        var note = await dbContext.LessonNotes
            .FirstOrDefaultAsync(n => n.StudentUserId == userId && n.LessonId == lessonId, cancellationToken);
        if (note is null) return NotFound(new ProblemDetails { Status = 404, Title = "Note not found" });

        dbContext.LessonNotes.Remove(note);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    public sealed record NoteResponse(Guid? Id, string? Content, int? PositionSeconds, DateTimeOffset? UpdatedAtUtc);
    public sealed record SaveNoteRequest(string Content, int? PositionSeconds);
}