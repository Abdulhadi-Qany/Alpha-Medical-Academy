using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Ai;

// Orchestrates AI features: availability, per-user request limits, daily cost caps, usage tracking.
public sealed class AiService(
    ApplicationDbContext dbContext,
    IAiProvider provider,
    IOptions<AiOptions> options) : IAiService
{
    private readonly AiOptions _options = options.Value;

    public bool IsFeatureEnabled(string feature) => _options.Enabled && IsEnabled(feature);

    public async Task<bool> IsEnabledAsync(string feature, CancellationToken cancellationToken)
    {
        var master = await GetSettingAsync("ai.enabled", cancellationToken);
        var enabled = master is null ? _options.Enabled : master == "true";
        if (!enabled) return false;
        var overrideValue = await GetSettingAsync($"ai.feature.{feature}", cancellationToken);
        return overrideValue is null ? IsEnabled(feature) : overrideValue == "true";
    }

    public async Task<AiResult> GenerateAsync(Guid userId, string feature, string prompt, string? context, CancellationToken cancellationToken)
    {
        if (!await IsEnabledAsync(feature, cancellationToken))
            throw new AiUnavailableException($"The '{feature}' AI feature is currently unavailable.");

        var todayStart = new DateTimeOffset(DateTimeOffset.UtcNow.Date, TimeSpan.Zero);
        var usage = dbContext.AiUsageRecords.AsNoTracking()
            .Where(u => u.UserId == userId && u.CreatedAtUtc >= todayStart);

        var requestsToday = await usage.CountAsync(cancellationToken);
        if (requestsToday >= _options.MaxRequestsPerUserPerDay)
            throw new AiLimitException("Daily AI request limit reached. Please try again tomorrow.");

        var costToday = await usage.SumAsync(u => (decimal?)u.CostUsd, cancellationToken) ?? 0m;
        if (costToday >= _options.MaxCostPerDayUsd)
            throw new AiLimitException("Daily AI cost budget exhausted.");

        var request = new AiRequest(userId, feature, prompt ?? string.Empty, context, 512);
        var result = await provider.GenerateAsync(request, cancellationToken);

        var cost = EstimateCost(result.TokensIn, result.TokensOut);

        dbContext.AiUsageRecords.Add(new AiUsageRecord
        {
            UserId = userId,
            Feature = feature,
            Provider = result.Provider,
            TokensIn = result.TokensIn,
            TokensOut = result.TokensOut,
            CostUsd = cost,
            Succeeded = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }

    private decimal EstimateCost(int tokensIn, int tokensOut)
    {
        var input = tokensIn / 1000m * _options.InputCostPer1kTokensUsd;
        var output = tokensOut / 1000m * _options.OutputCostPer1kTokensUsd;
        return Math.Round(input + output, 6);
    }

    private async Task<string?> GetSettingAsync(string key, CancellationToken cancellationToken)
        => await dbContext.SiteSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync(cancellationToken);

    private bool IsEnabled(string feature) => feature switch
    {
        AiFeatures.Assistant => _options.LearningAssistant,
        AiFeatures.Recommendations => _options.Recommendations,
        AiFeatures.StudyPlan => _options.StudyPlan,
        AiFeatures.Quiz => _options.QuizGeneration,
        AiFeatures.Flashcards => _options.Flashcards,
        AiFeatures.Summarize => _options.Summarization,
        AiFeatures.Support => _options.StudentSupport,
        AiFeatures.Explain => _options.QuestionExplanation,
        AiFeatures.Personalized => _options.PersonalizedLearning,
        AiFeatures.InstructorContent => _options.InstructorContent,
        AiFeatures.CourseQA => _options.CourseQA,
        _ => false
    };
}

public interface IAiService
{
    bool IsFeatureEnabled(string feature);
    Task<bool> IsEnabledAsync(string feature, CancellationToken cancellationToken);
    Task<AiResult> GenerateAsync(Guid userId, string feature, string prompt, string? context, CancellationToken cancellationToken);
}