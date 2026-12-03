using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace AlphaMedicalAcademy.Server.Common;

public sealed class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ValidationFilter> _logger;

    public ValidationFilter(IServiceProvider serviceProvider, ILogger<ValidationFilter> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            var validator = _serviceProvider.GetService(validatorType) as IValidator;

            if (validator is not null)
            {
                var validationContext = new ValidationContext<object>(argument);
                var result = await validator.ValidateAsync(validationContext);

                if (!result.IsValid)
                {
                    _logger.LogWarning("Validation failed for {Type}: {Errors}", argument.GetType().Name, result.Errors);
                    context.Result = new BadRequestObjectResult(new
                    {
                        title = "Validation failed",
                        status = 400,
                        errors = result.Errors.GroupBy(e => e.PropertyName).ToDictionary(
                            g => g.Key,
                            g => g.Select(e => e.ErrorMessage).ToArray()
                        )
                    });
                    return;
                }
            }
        }

        await next();
    }
}

public static class ValidationFilterExtensions
{
    public static IServiceCollection AddValidationFilter(this IServiceCollection services)
    {
        services.AddScoped<ValidationFilter>();
        services.AddControllers(options =>
        {
            options.Filters.AddService<ValidationFilter>();
        });
        return services;
    }
}