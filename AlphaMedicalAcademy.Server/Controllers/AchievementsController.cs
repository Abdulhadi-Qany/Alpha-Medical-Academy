using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/achievements")]
[Authorize]
public sealed class AchievementsController(ApplicationDbContext dbContext, IAchievementService achievementService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var achievements = await achievementService.GetAvailableAsync(cancellationToken);
        return Ok(achievements.Select(MapToResponse));
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var earned = await achievementService.GetEarnedAsync(studentId, cancellationToken);
        return Ok(earned.Select(MapEarnedToResponse));
    }

    [HttpPost("evaluate")]
    public async Task<IActionResult> Evaluate(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        await achievementService.EvaluateAndAwardAsync(studentId, cancellationToken);
        var earned = await achievementService.GetEarnedAsync(studentId, cancellationToken);
        return Ok(earned.Select(MapEarnedToResponse));
    }

    private static AchievementResponse MapToResponse(Achievement achievement) => new(
        achievement.Id,
        achievement.Code,
        achievement.Title,
        achievement.Description,
        achievement.IconUrl,
        achievement.Category.ToString(),
        achievement.Trigger.ToString(),
        achievement.TriggerThreshold,
        achievement.TriggerMetadata,
        achievement.XpReward,
        achievement.IsActive);

    private static EarnedAchievementResponse MapEarnedToResponse(StudentAchievement sa) => new(
        sa.Id,
        sa.AchievementId,
        sa.Achievement.Code,
        sa.Achievement.Title,
        sa.Achievement.Description,
        sa.Achievement.IconUrl,
        sa.Achievement.Category.ToString(),
        sa.Achievement.XpReward,
        sa.EarnedAtUtc);

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}

public sealed record AchievementResponse(
    Guid Id, string Code, string Title, string Description, string? IconUrl,
    string Category, string Trigger, int TriggerThreshold, string? TriggerMetadata,
    int XpReward, bool IsActive);

public sealed record EarnedAchievementResponse(
    Guid Id, Guid AchievementId, string Code, string Title, string Description,
    string? IconUrl, string Category, int XpReward, DateTimeOffset EarnedAtUtc);