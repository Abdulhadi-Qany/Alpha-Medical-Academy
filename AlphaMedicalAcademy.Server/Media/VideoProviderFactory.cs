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
}
