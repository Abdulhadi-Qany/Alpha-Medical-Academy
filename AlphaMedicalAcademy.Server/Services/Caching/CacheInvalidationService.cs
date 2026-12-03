using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace AlphaMedicalAcademy.Server.Services.Caching;

public sealed class CacheInvalidationService(
    IMemoryCache memoryCache,
    IDistributedCache? distributedCache = null) : ICacheInvalidationService
{
    private readonly ConcurrentDictionary<string, HashSet<string>> _prefixToKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte[]> _keyExists = new(StringComparer.OrdinalIgnoreCase);

    public void RegisterCacheKey(string key, string prefix)
    {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(prefix))
            return;

        _keyExists.TryAdd(key, Array.Empty<byte>());
        _prefixToKeys.AddOrUpdate(prefix,
            _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase) { key },
            (_, set) => { set.Add(key); return set; });
    }

    public async Task InvalidateByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            return;

        if (_prefixToKeys.TryRemove(prefix, out var keys))
        {
            foreach (var key in keys)
            {
                _keyExists.TryRemove(key, out _);
                memoryCache.Remove(key);
                if (distributedCache != null)
                {
                    await distributedCache.RemoveAsync(key, cancellationToken);
                }
            }
        }

        await InvalidateMemoryCacheByPrefixAsync(prefix, cancellationToken);
    }

    public async Task InvalidateByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;

        _keyExists.TryRemove(key, out _);
        memoryCache.Remove(key);
        if (distributedCache != null)
        {
            await distributedCache.RemoveAsync(key, cancellationToken);
        }

        foreach (var kvp in _prefixToKeys)
        {
            kvp.Value.Remove(key);
        }
    }

    private Task InvalidateMemoryCacheByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        if (memoryCache is MemoryCache memCache)
        {
            var field = typeof(MemoryCache).GetField("_coherentState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field?.GetValue(memCache) is IDictionary<object, object> coherentState)
            {
                var keysToRemove = coherentState.Keys
                    .OfType<string>()
                    .Where(k => k.StartsWith(prefix, StringComparison.Ordinal))
                    .ToList();

                foreach (var key in keysToRemove)
                {
                    memCache.Remove(key);
                    _keyExists.TryRemove(key, out _);
                    foreach (var kvp in _prefixToKeys)
                    {
                        kvp.Value.Remove(key);
                    }
                }
            }
        }
        return Task.CompletedTask;
    }
}