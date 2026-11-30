using AlphaMedicalAcademy.Server.Services.Notifications;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

// Seeds the default reusable email templates on startup.
public static class NotificationTemplateSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var templates = scope.ServiceProvider.GetRequiredService<EmailTemplateService>();
        await templates.EnsureSeededAsync(cancellationToken);
    }
}