using Npgsql;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Exceptions;
using Tersivanta.Api.Features.Identity.Exceptions;

namespace Tersivanta.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            var traceId = context.TraceIdentifier;
            logger.LogError(exception, "Unhandled API exception. Type: {ExceptionType}, TraceId: {TraceId}", exception.GetType().Name, traceId);
            var mapped = MapException(exception);
            context.Response.StatusCode = mapped.StatusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(ApiResponse.Fail(mapped.Message, mapped.Errors ?? new ApiError(mapped.Code, traceId)), context.RequestAborted);
        }
    }

    private static (int StatusCode, string Code, string Message, object? Errors) MapException(Exception exception)
    {
        if (exception is AppException appException)
        {
            return ((int)appException.StatusCode, "REQUEST_FAILED", appException.Message, appException.Errors);
        }

        return exception switch
        {
            MfaRequiredException => (StatusCodes.Status401Unauthorized, "MFA_REQUIRED", exception.Message, null),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "NOT_FOUND", exception.Message, null),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "AUTHENTICATION_REQUIRED", "Authentication is required.", null),
            InvalidOperationException => (StatusCodes.Status409Conflict, "CONFLICT", exception.Message, null),
            PostgresException { SqlState: "23505" } => (StatusCodes.Status409Conflict, "CONFLICT", "The requested change conflicts with existing data.", null),
            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred.", null),
        };
    }
}
