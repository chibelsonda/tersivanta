using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Administration.Entities;
using Tersivanta.Api.Features.Administration.Requests;
using Tersivanta.Api.Features.Administration.Responses;

namespace Tersivanta.Api.Features.Administration.Services;

public sealed class AdministrationService(AppDbContext db)
{
    public async Task<AdministrationOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var users = await db.Users.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.DisplayName)
            .Select(item => new AdminUserResponse(item.PublicId, item.DisplayName, item.Email, item.Role, item.IsActive))
            .ToListAsync(cancellationToken);
        var auditEvents = await db.AuditEvents.AsNoTracking()
            .Include(item => item.ActorUser)
            .Where(item => item.InstitutionId == institutionId)
            .OrderByDescending(item => item.OccurredAtUtc)
            .Take(100)
            .Select(item => new AuditEventResponse(item.PublicId, item.Action, item.EntityType, item.EntityPublicId, item.Details, item.ActorUser == null ? "System" : item.ActorUser.DisplayName, item.OccurredAtUtc))
            .ToListAsync(cancellationToken);
        return new(SupportedRoles, users, auditEvents);
    }

    public async Task<AdminUserResponse> UpdateUserAccessAsync(ClaimsPrincipal user, Guid publicId, UpdateUserAccessRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var target = await db.Users.SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The user was not found in the authorized institution scope.");
        var actorId = await GetUserIdAsync(user, institutionId, cancellationToken);
        if (actorId == target.Id && !request.IsActive)
        {
            throw new InvalidOperationException("You cannot deactivate your own administrator session.");
        }

        var previousRole = target.Role;
        var previousStatus = target.IsActive;
        target.Role = request.Role.Trim().ToLowerInvariant();
        target.IsActive = request.IsActive;
        db.AuditEvents.Add(new AuditEvent
        {
            InstitutionId = institutionId,
            ActorUserId = actorId,
            Action = "user.access.updated",
            EntityType = "User",
            EntityPublicId = target.PublicId,
            Details = $"Role {previousRole} → {target.Role}; active {previousStatus} → {target.IsActive}.",
        });
        await db.SaveChangesAsync(cancellationToken);
        return new(target.PublicId, target.DisplayName, target.Email, target.Role, target.IsActive);
    }

    private static readonly string[] SupportedRoles = [
        "admin",
        "registrar",
        "admission_officer",
        "faculty",
        "scheduler",
        "accounting",
        "scholarship_officer",
        "student_services",
    ];

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");

    private async Task<long?> GetUserIdAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? await db.Users.Where(item => item.PublicId == publicId && item.InstitutionId == institutionId).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            : null;
}
