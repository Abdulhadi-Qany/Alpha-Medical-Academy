using System.Diagnostics;

namespace AlphaMedicalAcademy.Server.Middleware;

public sealed class SlowRequestMiddleware(
    RequestDelegate next,
    ILogger<SlowRequestMiddleware> logger)
{
    private static readonly TimeSpan Threshold = TimeSpan.FromMilliseconds(
        int.TryParse(Environment.GetEnvironmentVariable("PERFORMANCE_SLOW_REQUEST_MS"), out var ms)
            ? ms
            : 1000);

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        await next(context);
        stopwatch.Stop();

        if (stopwatch.Elapsed > Threshold)
        {
            logger.LogWarning(
                "Slow request: {Method} {Path} completed in {ElapsedMilliseconds} ms with status {StatusCode}",
                context.Request.Method,
                context.Request.Path,
                stopwatch.ElapsedMilliseconds,
                context.Response.StatusCode);
        }
    }
}
