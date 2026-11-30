using AlphaMedicalAcademy.Server.Discovery;

namespace AlphaMedicalAcademy.Server.Recommendations;

/// <summary>
/// Supplies explainable course recommendations for a student. The default implementation is
/// rule-based (<see cref="RuleBasedRecommendationProvider"/>); an AI-backed provider can be
/// swapped in later without touching the controller (see <see cref="AiRecommendationProvider"/>).
/// </summary>
public interface IRecommendationProvider
{
    Task<PagedRecommendationResponse> GetRecommendationsAsync(
        Guid studentId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}