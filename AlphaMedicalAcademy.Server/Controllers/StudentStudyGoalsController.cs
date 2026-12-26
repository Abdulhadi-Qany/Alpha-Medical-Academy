using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/student/study-goals")]
[Authorize]
public sealed class StudentStudyGoalsController(ApplicationDbContext dbContext, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var goals = await dbContext.StudyGoals.AsNoTracking()
            .Where(g => g.StudentUserId == studentId)
            .OrderByDescending(g => g.UpdatedAtUtc)
            .Select(g => new StudyGoalResponse(g.Id, g.Title, g.TargetMinutesPerWeek, g.CreatedAtUtc, g.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(goals);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] StudyGoalRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest(new ProblemDetails { Title = "Title is required." });
        if (request.TargetMinutesPerWeek < 15 || request.TargetMinutesPerWeek > 10080) return BadRequest(new ProblemDetails { Title = "Target must be between 15 and 10080 minutes per week." });

        var goal = new StudyGoal
        {
            StudentUserId = studentId,
            Title = request.Title.Trim(),
            TargetMinutesPerWeek = request.TargetMinutesPerWeek
        };
        dbContext.StudyGoals.Add(goal);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetMine), new StudyGoalResponse(goal.Id, goal.Title, goal.TargetMinutesPerWeek, goal.CreatedAtUtc, goal.UpdatedAtUtc));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] StudyGoalRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var goal = await dbContext.StudyGoals.FirstOrDefaultAsync(g => g.Id == id && g.StudentUserId == studentId, cancellationToken);
        if (goal is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest(new ProblemDetails { Title = "Title is required." });
        if (request.TargetMinutesPerWeek < 15 || request.TargetMinutesPerWeek > 10080) return BadRequest(new ProblemDetails { Title = "Target must be between 15 and 10080 minutes per week." });

        goal.Title = request.Title.Trim();
        goal.TargetMinutesPerWeek = request.TargetMinutesPerWeek;
        goal.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StudyGoalResponse(goal.Id, goal.Title, goal.TargetMinutesPerWeek, goal.CreatedAtUtc, goal.UpdatedAtUtc));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var goal = await dbContext.StudyGoals.FirstOrDefaultAsync(g => g.Id == id && g.StudentUserId == studentId, cancellationToken);
        if (goal is null) return NotFound();
        dbContext.StudyGoals.Remove(goal);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public sealed record StudyGoalRequest(string Title, int TargetMinutesPerWeek);
public sealed record StudyGoalResponse(Guid Id, string Title, int TargetMinutesPerWeek, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);