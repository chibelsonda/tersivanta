using Tersivanta.Api.Common.Api;

namespace Tersivanta.Api.Middleware;

public sealed class ApiStatusCodeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);
        if (context.Response.HasStarted || context.Response.ContentLength is not null || context.Response.StatusCode is not (401 or 403))
        {
            return;
        }

        var message = context.Response.StatusCode == 401 ? "Authentication is required." : "You are not authorized to access this resource.";
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(ApiResponse.Fail(message, new ApiError(context.Response.StatusCode == 401 ? "AUTHENTICATION_REQUIRED" : "FORBIDDEN", context.TraceIdentifier)), context.RequestAborted);
    }
}
