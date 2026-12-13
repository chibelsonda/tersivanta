using Microsoft.EntityFrameworkCore;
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
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "CONFLICT", "The record changed while you were working. Reload and try again.", null),
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
                => (StatusCodes.Status409Conflict, "CONFLICT", "The requested change conflicts with existing data.", null),
            PostgresException { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected } }
                => (StatusCodes.Status409Conflict, "CONFLICT", "A concurrent transaction changed the data. Reload and try again.", null),
            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred.", null),
        };
    }
}
