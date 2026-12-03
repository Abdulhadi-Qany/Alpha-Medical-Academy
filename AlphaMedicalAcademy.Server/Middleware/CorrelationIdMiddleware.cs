using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AlphaMedicalAcademy.Server.Middleware;

public sealed class CorrelationIdMiddleware
{
    private const string CorrelationIdHeader = "X-Correlation-ID";
    private const string CorrelationIdLogProperty = "CorrelationId";
    private static readonly ActivitySource ActivitySource = new("AlphaMedicalAcademy.Server");

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(CorrelationIdHeader, out var headerValue)
            ? headerValue.ToString()
            : Activity.Current?.Id ?? Guid.NewGuid().ToString("N")[..12];

        context.Response.Headers[CorrelationIdHeader] = correlationId;
        context.Items[CorrelationIdLogProperty] = correlationId;

        using var scope = _logger.BeginScope(new Dictionary<string, object> { [CorrelationIdLogProperty] = correlationId });
        using var activity = ActivitySource.StartActivity("HTTP Request", ActivityKind.Server, correlationId);

        _logger.LogInformation("Request started: {Method} {Path}", context.Request.Method, context.Request.Path);

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Request failed: {Method} {Path}", context.Request.Method, context.Request.Path);
            throw;
        }
        finally
        {
            _logger.LogInformation("Request completed: {Method} {Path} - {StatusCode}", context.Request.Method, context.Request.Path, context.Response.StatusCode);
        }
    }
}

public static class CorrelationIdMiddlewareExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CorrelationIdMiddleware>();
    }
}