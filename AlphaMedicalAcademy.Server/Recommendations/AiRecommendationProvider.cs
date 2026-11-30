using AlphaMedicalAcademy.Server.Discovery;

namespace AlphaMedicalAcademy.Server.Recommendations;

/// <summary>
/// Optional future extension point for an AI-backed recommendation provider.
///
/// This is intentionally not registered by default. To enable it, register it in <c>Program.cs</c>
/// instead of <see cref="RuleBasedRecommendationProvider"/>:
///
/// <code>
/// builder.Services.AddScoped&lt;IRecommendationProvider, AiRecommendationProvider&gt;();
/// </code>
///
/// Until an AI model is wired up, it transparently delegates to the rule-based engine so behaviour
/// is unchanged. Replace the body of <see cref="GetRecommendationsAsync"/> with a call to your model
/// (e.g. an embedding similarity or a hosted recommender) that returns scored courses plus reasons.
/// </summary>
public sealed class AiRecommendationProvider(
    RuleBasedRecommendationProvider fallback,
    ILogger<AiRecommendationProvider> logger) : IRecommendationProvider
{
    public Task<PagedRecommendationResponse> GetRecommendationsAsync(
        Guid studentId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "AI recommendation provider invoked for student {StudentId}; falling back to rule-based engine until a model is configured.",
            studentId);

        return fallback.GetRecommendationsAsync(studentId, page, pageSize, cancellationToken);
    }
}