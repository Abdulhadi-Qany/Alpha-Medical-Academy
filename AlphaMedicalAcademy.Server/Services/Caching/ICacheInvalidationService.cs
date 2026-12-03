namespace AlphaMedicalAcademy.Server.Services.Caching;

public interface ICacheInvalidationService
{
    Task InvalidateByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
    Task InvalidateByKeyAsync(string key, CancellationToken cancellationToken = default);
    void RegisterCacheKey(string key, string prefix);
}