using AlphaMedicalAcademy.Server.Services.Content;

namespace AlphaMedicalAcademy.Server.Services.Content;

// Periodically publishes content whose scheduled publish time has elapsed.
public sealed class ScheduledPublishBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<ScheduledPublishBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<ScheduledPublishService>();
                await service.PublishDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Scheduled publication pass failed.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}