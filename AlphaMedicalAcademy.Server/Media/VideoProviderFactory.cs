using AlphaMedicalAcademy.Server.Data;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Media;

public sealed class VideoProviderFactory
{
    private readonly IReadOnlyDictionary<VideoProviderType, IVideoProvider> providers;
    private readonly VideoProviderOptions options;

    public VideoProviderFactory(IEnumerable<IVideoProvider> registeredProviders, IOptions<VideoProviderOptions> options)
    {
        providers = registeredProviders.ToDictionary(provider => provider.ProviderType);
        this.options = options.Value;
    }

    public IVideoProvider GetDefault() => Get(options.DefaultProvider);

    public IVideoProvider Get(VideoProviderType provider)
    {
        if (providers.TryGetValue(provider, out var registered)) return registered;
        throw new InvalidOperationException($"Video provider {provider} is not registered.");
    }

    public IVideoProvider GetOrDefault(VideoProviderType provider)
    {
        if (providers.TryGetValue(provider, out var registered)) return registered;
        return GetDefault();
    }

    public bool IsProviderConfigured(VideoProviderType provider)
    {
        if (!providers.ContainsKey(provider)) return false;
        
        return provider switch
        {
            VideoProviderType.Mux => !string.IsNullOrWhiteSpace(options.Mux.TokenId) && !string.IsNullOrWhiteSpace(options.Mux.TokenSecret),
            VideoProviderType.CloudflareStream => !string.IsNullOrWhiteSpace(options.CloudflareStream.AccountId) && !string.IsNullOrWhiteSpace(options.CloudflareStream.ApiToken),
            VideoProviderType.BunnyStream => !string.IsNullOrWhiteSpace(options.BunnyStream.LibraryId) && !string.IsNullOrWhiteSpace(options.BunnyStream.ApiKey),
            _ => true
        };
    }

    public IEnumerable<VideoProviderType> GetAvailableProviders()
    {
        return providers.Keys.Where(IsProviderConfigured);
    }
}
