using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace RuTeams.Api.Infrastructure;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ValidationFilter<TRequest> : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var validator = context.HttpContext.RequestServices.GetService<IValidator<TRequest>>();
        if (validator is null)
        {
            await next();
            return;
        }

        var request = context.ActionArguments.Values.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            await next();
            return;
        }

        var validationResult = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (validationResult.IsValid)
        {
            await next();
            return;
        }

        var errors = validationResult.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        context.Result = new ObjectResult(new ErrorResponse("Validation", "Validation failed.", errors))
        {
            StatusCode = StatusCodes.Status400BadRequest
        };
    }

    private static string ToCamelCase(string name) => string.IsNullOrEmpty(name)
        ? name
        : char.ToLowerInvariant(name[0]) + name[1..];
}