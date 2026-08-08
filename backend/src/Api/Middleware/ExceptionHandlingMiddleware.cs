using System.Text.Json;
using Api.Common;
using Domain.Exceptions;

namespace Api.Middleware;

/// <summary>
/// Translates the domain exception vocabulary into HTTP status codes and the shared
/// error envelope. Unexpected exceptions are logged in full but reported generically.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await WriteAsync(context, ex);
        }
    }

    private async Task WriteAsync(HttpContext context, Exception exception)
    {
        var (status, error) = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, new ApiError(e.Message)),
            ForbiddenException e => (StatusCodes.Status403Forbidden, new ApiError(e.Message)),
            BusinessRuleException e => (StatusCodes.Status409Conflict, new ApiError(e.Message)),
            _ => (StatusCodes.Status500InternalServerError, new ApiError("An unexpected error occurred."))
        };

        if (status == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(error, JsonOptions));
    }
}
