using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Api.Common;

/// <summary>
/// Runs any registered FluentValidation validator for the action's body arguments and
/// short-circuits with a 422 and the shared error envelope when validation fails.
/// </summary>
public sealed class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _services;

    public ValidationFilter(IServiceProvider services)
    {
        _services = services;
    }

    /// <summary>
    /// Runs just before the controller action. It inspects each bound argument, looks
    /// for a matching validator in the DI container, and either lets the action run or
    /// replaces it with a 422 response.
    /// </summary>
    /// <param name="next">Invokes the controller action. Not calling it cancels the action.</param>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // The bound parameters of the action about to run: request bodies, route ids, query objects.
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            // Reflection builds the closed type, e.g. IValidator<LoginRequest>, from the
            // argument's runtime type — so no lookup table of "type -> validator" is needed.
            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            // No validator registered for this type? Then it simply has no rules — skip it.
            if (_services.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument));
            // Setting context.Result short-circuits the pipeline: the action never runs and
            // this response is returned instead.
            if (!result.IsValid)
            {
                var errors = result.Errors.Select(e => e.ErrorMessage).ToList();
                context.Result = new ObjectResult(new ApiError("Validation failed.", errors))
                {
                    StatusCode = StatusCodes.Status422UnprocessableEntity
                };
                return;
            }
        }

        // Everything validated — let the controller action run.
        await next();
    }
}
