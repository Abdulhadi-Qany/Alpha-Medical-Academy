using AlphaMedicalAcademy.Server.Services.Instructor;

namespace AlphaMedicalAcademy.Server.Services.Live;

public sealed class LiveClassReminderBackgroundService(IServiceScopeFactory scopeFactory, ILogger<LiveClassReminderBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var liveClasses = scope.ServiceProvider.GetRequiredService<LiveClassService>();
                var dispatched = await liveClasses.DispatchDueRemindersAsync(stoppingToken);
                if (dispatched > 0)
                    logger.LogInformation("Dispatched {Count} live class reminders.", dispatched);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Live class reminder dispatch failed.");
            }
            await Task.Delay(Interval, stoppingToken);
        }
    }
}