using System.Text.Json;
using AlphaMedicalAcademy.Server.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Middleware;

public sealed class ApiExceptionMiddleware(
    RequestDelegate next,
    ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
        }
        catch (UnauthorizedAccessException exception)
        {
            await WriteProblemAsync(context, StatusCodes.Status401Unauthorized, "Authentication is required.",
                exception.Message);
        }
        catch (ResourceNotFoundException exception)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, "The requested resource was not found.",
                exception.Message);
        }
        catch (BusinessRuleException exception)
        {
            await WriteProblemAsync(context, StatusCodes.Status422UnprocessableEntity, "The request conflicts with a business rule.",
                exception.Message);
        }
        catch (ResourceConflictException exception)
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "The resource request conflicts with current state.",
                exception.Message);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogWarning(exception, "Database concurrency conflict for {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "The resource changed concurrently.",
                "Reload the resource and retry.");
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Database update failed for {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "The database operation could not be completed.",
                "An internal data error occurred.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled request failure for {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "An unexpected error occurred.",
                "An internal server error occurred.");
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int status,
        string title,
        string detail)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        context.Response.Headers.CacheControl = "no-store";

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        await context.Response.WriteAsJsonAsync(problem,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }
}
