using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Administration.Entities;
using Tersivanta.Api.Features.Administration.Requests;
using Tersivanta.Api.Features.Administration.Responses;
using Tersivanta.Api.Features.Identity.Entities;

namespace Tersivanta.Api.Features.Administration.Services;

public sealed class AdministrationService(AppDbContext db)
{
    public async Task<AdministrationOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var institution = await db.Institutions.SingleAsync(item => item.Id == institutionId, cancellationToken);
        var users = await db.Users.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.DisplayName)
            .Select(item => new AdminUserResponse(item.PublicId, item.DisplayName, item.Email, item.Role, item.IsActive, item.MfaEnabled))
            .ToListAsync(cancellationToken);
        var auditEvents = await db.AuditEvents.AsNoTracking()
            .Include(item => item.ActorUser)
            .Where(item => item.InstitutionId == institutionId)
            .OrderByDescending(item => item.OccurredAtUtc)
            .Take(100)
            .Select(item => new AuditEventResponse(item.PublicId, item.Action, item.EntityType, item.EntityPublicId, item.Details, item.ActorUser == null ? "System" : item.ActorUser.DisplayName, item.OccurredAtUtc))
            .ToListAsync(cancellationToken);
        var activeUsersWithoutMfa = users.Count(item => item.IsActive && !item.MfaEnabled);
        return new(SupportedRoles, users, auditEvents, new(institution.RequireMfa, activeUsersWithoutMfa));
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
        return new(target.PublicId, target.DisplayName, target.Email, target.Role, target.IsActive, target.MfaEnabled);
    }

    public async Task<ProvisionUsersResponse> ProvisionUsersAsync(ClaimsPrincipal user, ProvisionUsersRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var institution = await db.Institutions.SingleAsync(item => item.Id == institutionId, cancellationToken);
        if (institution.RequireMfa)
        {
            throw new InvalidOperationException("Disable mandatory MFA or pre-enroll the new account before provisioning users.");
        }

        var actorId = await GetUserIdAsync(user, institutionId, cancellationToken);
        var created = new List<ProvisionedUserResponse>();
        var skipped = new List<string>();
        var passwordHasher = new PasswordHasher<User>();
        var lines = request.Csv.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines)
        {
            if (line.StartsWith("email,", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var parts = line.Split(',', 4, StringSplitOptions.TrimEntries);
            if (parts.Length != 4)
            {
                skipped.Add($"{line}: expected email,display name,role,temporary password.");
                continue;
            }

            var email = parts[0].ToLowerInvariant();
            var displayName = parts[1];
            var role = parts[2].ToLowerInvariant();
            var password = parts[3];
            if (!email.Contains('@') || string.IsNullOrWhiteSpace(displayName) || !SupportedRoles.Contains(role) || password.Length < 12)
            {
                skipped.Add($"{email}: invalid email, display name, role or temporary password.");
                continue;
            }

            if (await db.Users.AnyAsync(item => item.Email == email, cancellationToken))
            {
                skipped.Add($"{email}: an account already exists.");
                continue;
            }

            var newUser = new User
            {
                InstitutionId = institutionId,
                Email = email,
                DisplayName = displayName,
                Role = role,
                PasswordHash = "",
            };
            newUser.PasswordHash = passwordHasher.HashPassword(newUser, password);
            db.Users.Add(newUser);
            db.AuditEvents.Add(new AuditEvent
            {
                InstitutionId = institutionId,
                ActorUserId = actorId,
                Action = "user.provisioned",
                EntityType = "User",
                EntityPublicId = newUser.PublicId,
                Details = $"Provisioned {newUser.Email} with role {newUser.Role}.",
            });
            created.Add(new(newUser.PublicId, newUser.DisplayName, newUser.Email, newUser.Role, newUser.IsActive));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new(created, skipped);
    }

    public async Task<MfaPolicyResponse> UpdateMfaPolicyAsync(ClaimsPrincipal user, UpdateMfaPolicyRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var institution = await db.Institutions.SingleAsync(item => item.Id == institutionId, cancellationToken);
        var activeUsersWithoutMfa = await db.Users.CountAsync(item => item.InstitutionId == institutionId && item.IsActive && !item.MfaEnabled, cancellationToken);
        if (request.Required && activeUsersWithoutMfa > 0)
        {
            throw new InvalidOperationException($"Enroll all {activeUsersWithoutMfa} active users in MFA before enabling the mandatory policy.");
        }

        var actorId = await GetUserIdAsync(user, institutionId, cancellationToken);
        institution.RequireMfa = request.Required;
        db.AuditEvents.Add(new AuditEvent
        {
            InstitutionId = institutionId,
            ActorUserId = actorId,
            Action = "institution.mfa-policy.updated",
            EntityType = "Institution",
            EntityPublicId = institution.PublicId,
            Details = $"Mandatory MFA set to {institution.RequireMfa}.",
        });
        await db.SaveChangesAsync(cancellationToken);
        return new(institution.RequireMfa, activeUsersWithoutMfa);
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
