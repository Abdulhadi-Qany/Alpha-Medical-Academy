using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Storage;

public static class StorageServiceExtensions
{
    public static IServiceCollection AddStorageServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StorageOptions>(configuration.GetSection("Storage"));

        services.AddSingleton<IStorageProvider>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            return options.Provider switch
            {
                StorageProviderType.Local => sp.GetRequiredService<LocalStorageProvider>(),
                StorageProviderType.AzureBlob => sp.GetRequiredService<AzureBlobStorageProvider>(),
                StorageProviderType.S3 => sp.GetRequiredService<S3StorageProvider>(),
                _ => throw new InvalidOperationException($"Unknown storage provider: {options.Provider}")
            };
        });

        services.AddSingleton<LocalStorageProvider>();
        services.AddSingleton<AzureBlobStorageProvider>();
        services.AddSingleton<S3StorageProvider>();
        services.AddScoped<IStorageService, StorageService>();

        return services;
    }
}