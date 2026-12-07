using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Administration.Entities;

namespace Tersivanta.Api.Middleware;

public sealed class AuditRequestMiddleware(RequestDelegate next, ILogger<AuditRequestMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        var shouldAudit = IsMutation(context.Request.Method) &&
            context.Request.Path.StartsWithSegments("/api/v1");

        await next(context);

        if (!shouldAudit || context.Response.StatusCode is < 200 or >= 400 ||
            !long.TryParse(context.User.FindFirstValue("institution_id"), out var institutionId))
        {
            return;
        }

        try
        {
            var actorId = await FindActorIdAsync(context.User, institutionId, db, context.RequestAborted);
            var path = context.Request.Path.Value ?? "/";

            db.AuditEvents.Add(new AuditEvent
            {
                InstitutionId = institutionId,
                ActorUserId = actorId,
                Action = $"request.{context.Request.Method.ToLowerInvariant()}",
                EntityType = "ApiEndpoint",
                Details = $"{context.Request.Method} {path} completed with HTTP {context.Response.StatusCode}.",
            });
            await db.SaveChangesAsync(context.RequestAborted);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to record the audit event for {Method} {Path}.", context.Request.Method, context.Request.Path);
        }
    }

    private static bool IsMutation(string method) =>
        HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

    private static Task<long?> FindActorIdAsync(ClaimsPrincipal user, long institutionId, AppDbContext db, CancellationToken cancellationToken) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? db.Users
                .Where(item => item.PublicId == publicId && item.InstitutionId == institutionId)
                .Select(item => (long?)item.Id)
                .SingleOrDefaultAsync(cancellationToken)
            : Task.FromResult<long?>(null);
}
