using AlphaMedicalAcademy.Server.Configuration;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Subscriptions;

// Periodically expires lapsed subscriptions, creates auto-renewal invoices, and advances retries.
public sealed class SubscriptionBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<SubscriptionOptions> options,
    ILogger<SubscriptionBackgroundService> logger) : BackgroundService
{
    private readonly SubscriptionOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.BackgroundIntervalMinutes));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<SubscriptionService>();
                await service.ExpireSubscriptionsAsync(stoppingToken);
                await service.ProcessRenewalsAsync(stoppingToken);
                await service.RetryFailedInvoicesAsync(stoppingToken);
                await service.SendRenewalRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Subscription background maintenance failed.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}