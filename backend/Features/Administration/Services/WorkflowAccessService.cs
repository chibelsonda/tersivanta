using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Administration.Entities;
using Tersivanta.Api.Features.Administration.Requests;
using Tersivanta.Api.Features.Administration.Responses;

namespace Tersivanta.Api.Features.Administration.Services;

public sealed class WorkflowAccessService(AppDbContext db)
{
    public async Task<bool> AllowsAsync(ClaimsPrincipal user, string operation, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        if (user.IsInRole("admin")) return true;
        var role = user.FindFirstValue(ClaimTypes.Role);
        if (!WorkflowPermissions.IsManagedRole(operation, role)) return false;

        return !await db.WorkflowRolePermissions.AnyAsync(
            entry => entry.InstitutionId == institutionId && entry.Role == role && entry.Operation == operation, cancellationToken);
    }

    public async Task<WorkflowAccessResponse> GetAccessAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var role = user.FindFirstValue(ClaimTypes.Role);
        var denied = await db.WorkflowRolePermissions.AsNoTracking()
            .Where(entry => entry.InstitutionId == institutionId && entry.Role == role)
            .Select(entry => entry.Operation).ToListAsync(cancellationToken);
        var allowed = WorkflowPermissions.Catalog
            .Where(entry => user.IsInRole("admin") || (entry.Roles.Any(candidate => candidate == role) && !denied.Contains(entry.Key)))
            .Select(entry => entry.Key).ToArray();

        return new(await GetRulesAsync(institutionId, cancellationToken), allowed, WorkflowPermissions.CanManage(user));
    }

    public async Task<WorkflowConfigurationResponse> GetConfigurationAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var denied = await db.WorkflowRolePermissions.AsNoTracking().Where(entry => entry.InstitutionId == institutionId).ToListAsync(cancellationToken);
        var permissions = WorkflowPermissions.Catalog
            .SelectMany(entry => entry.Roles.Select(role => new WorkflowPermissionResponse(entry.Key, entry.Label, role,
                !denied.Any(overrideEntry => overrideEntry.Operation == entry.Key && overrideEntry.Role == role)))).ToArray();
        return new(await GetRulesAsync(institutionId, cancellationToken), permissions);
    }

    public async Task<WorkflowConfigurationResponse> UpdatePermissionAsync(
        ClaimsPrincipal user, UpdateWorkflowPermissionRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var allowed = request.Allowed!.Value;
        var entry = await db.WorkflowRolePermissions.SingleOrDefaultAsync(item => item.InstitutionId == institutionId
            && item.Operation == request.Operation && item.Role == request.Role, cancellationToken);

        if (entry is null && !allowed)
            db.WorkflowRolePermissions.Add(new() { InstitutionId = institutionId, Operation = request.Operation, Role = request.Role });
        else if (entry is not null && allowed)
            db.WorkflowRolePermissions.Remove(entry);
        else
            return await GetConfigurationAsync(user, cancellationToken);

        await AddAuditAsync(user, institutionId, "workflow.permission.updated", $"{request.Operation} for {request.Role}: {(allowed ? "allowed" : "denied")}.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await GetConfigurationAsync(user, cancellationToken);
    }

    public async Task<WorkflowRulesResponse> UpdateRulesAsync(
        ClaimsPrincipal user, UpdateWorkflowRulesRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var institution = await db.Institutions.SingleAsync(item => item.Id == institutionId, cancellationToken);
        institution.RequireAdmissionRecommendation = request.RequireAdmissionRecommendation!.Value;
        institution.RequireIndependentEnrollmentConfirmation = request.RequireIndependentEnrollmentConfirmation!.Value;
        await AddAuditAsync(user, institutionId, "workflow.rules.updated",
            $"Admission recommendation: {institution.RequireAdmissionRecommendation}. Independent enrollment confirmation: {institution.RequireIndependentEnrollmentConfirmation}.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return new(institution.RequireAdmissionRecommendation, institution.RequireIndependentEnrollmentConfirmation);
    }

    private Task<WorkflowRulesResponse> GetRulesAsync(long institutionId, CancellationToken cancellationToken) =>
        db.Institutions.AsNoTracking().Where(institution => institution.Id == institutionId)
            .Select(institution => new WorkflowRulesResponse(institution.RequireAdmissionRecommendation,
                institution.RequireIndependentEnrollmentConfirmation)).SingleAsync(cancellationToken);

    private async Task AddAuditAsync(ClaimsPrincipal user, long institutionId, string action, string details, CancellationToken cancellationToken)
    {
        var actorPublicId = InstitutionAccess.RequireAccountPublicId(user);
        var actorId = await db.Users.Where(account => account.PublicId == actorPublicId && account.InstitutionId == institutionId)
            .Select(account => account.Id).SingleAsync(cancellationToken);
        db.AuditEvents.Add(new() { InstitutionId = institutionId, ActorUserId = actorId, Action = action, EntityType = "WorkflowConfiguration", Details = details });
    }

    private static long RequireInstitutionId(ClaimsPrincipal user) =>
        long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
            ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
