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
    public Task<PortalPolicyResponse> GetPortalPolicyAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        return db.Institutions.Where(item => item.Id == institutionId)
            .Select(item => new PortalPolicyResponse(item.AllowApplicantRegistration, item.AllowSelfEnrollment)).SingleAsync(cancellationToken);
    }

    public async Task<PortalPolicyResponse> UpdatePortalPolicyAsync(ClaimsPrincipal user, UpdatePortalPolicyRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var institution = await db.Institutions.SingleAsync(item => item.Id == institutionId, cancellationToken);
        institution.AllowApplicantRegistration = request.AllowApplicantRegistration;
        institution.AllowSelfEnrollment = request.AllowSelfEnrollment;
        await db.SaveChangesAsync(cancellationToken);
        return new(institution.AllowApplicantRegistration, institution.AllowSelfEnrollment);
    }

    public async Task<AdministrationOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var institution = await db.Institutions.SingleAsync(item => item.Id == institutionId, cancellationToken);
        var users = await db.Users.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.DisplayName)
            .Select(item => new AdminUserResponse(item.PublicId, item.DisplayName, item.Email, item.Role, item.IsActive, item.MfaEnabled, item.Campus == null ? null : item.Campus.PublicId, item.Department == null ? null : item.Department.PublicId, item.ClearanceOffice))
            .ToListAsync(cancellationToken);
        var auditEvents = await db.AuditEvents.AsNoTracking()
            .Include(item => item.ActorUser)
            .Where(item => item.InstitutionId == institutionId)
            .OrderByDescending(item => item.OccurredAtUtc)
            .Take(100)
            .Select(item => new AuditEventResponse(item.PublicId, item.Action, item.EntityType, item.EntityPublicId, item.Details, item.ActorUser == null ? "System" : item.ActorUser.DisplayName, item.OccurredAtUtc))
            .ToListAsync(cancellationToken);
        var activeUsersWithoutMfa = users.Count(item => item.IsActive && !item.MfaEnabled);
        var campuses = await db.Campuses.AsNoTracking().Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.Name).Select(item => new AccessScopeOption(item.PublicId, item.Name)).ToListAsync(cancellationToken);
        var departments = await db.Departments.AsNoTracking().Where(item => item.InstitutionId == institutionId)
            .OrderBy(item => item.Name).Select(item => new AccessScopeOption(item.PublicId, item.Name)).ToListAsync(cancellationToken);
        return new(SupportedRoles, users, auditEvents, new(institution.RequireMfa, activeUsersWithoutMfa), campuses, departments);
    }

    public async Task<AdminUserResponse> UpdateUserAccessAsync(ClaimsPrincipal user, Guid publicId, UpdateUserAccessRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var target = await db.Users.Include(item => item.Campus).Include(item => item.Department).SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The user was not found in the authorized institution scope.");
        var actorId = await GetUserIdAsync(user, institutionId, cancellationToken);
        if (actorId == target.Id && (!request.IsActive || !request.Role.Equals("admin", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("You cannot remove your own administrator access.");
        }

        if (string.Equals(request.Role.Trim(), "student", StringComparison.OrdinalIgnoreCase)
            && !await db.Students.AnyAsync(item => item.Email.ToLower() == target.Email && item.Program!.InstitutionId == institutionId, cancellationToken))
            throw new InvalidOperationException("Create or convert the student record before assigning student access.");
        if (string.Equals(request.Role.Trim(), "applicant", StringComparison.OrdinalIgnoreCase)
            && !await db.Applicants.AnyAsync(item => item.AccountId == target.Id && item.InstitutionId == institutionId, cancellationToken))
            throw new InvalidOperationException("The account must be linked to an applicant record.");
        var previousRole = target.Role;
        var previousStatus = target.IsActive;
        target.Role = request.Role.Trim().ToLowerInvariant();
        target.IsActive = request.IsActive;
        if (target.Role == "admin" && (target.CampusId != null || target.DepartmentId != null || target.ClearanceOffice != null))
            throw new InvalidOperationException("Clear the account scope before assigning the institution administrator role.");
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
        return ToUser(target);
    }

    public async Task<AdminUserResponse> UpdateUserScopeAsync(ClaimsPrincipal user, Guid publicId, UpdateUserScopeRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var target = await db.Users.SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The account was not found.");
        var campus = request.CampusPublicId is null ? null : await db.Campuses
            .SingleOrDefaultAsync(item => item.PublicId == request.CampusPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The campus was not found.");
        var department = request.DepartmentPublicId is null ? null : await db.Departments.Include(item => item.College)
            .SingleOrDefaultAsync(item => item.PublicId == request.DepartmentPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The department was not found.");
        var office = string.IsNullOrWhiteSpace(request.ClearanceOffice) ? null : request.ClearanceOffice.Trim();
        if (target.Role == "admin" && (campus != null || department != null || office != null))
            throw new InvalidOperationException("Institution administrators require institution-wide access.");
        if (campus != null && department?.College?.CampusId is long departmentCampus && campus.Id != departmentCampus)
            throw new InvalidOperationException("The department belongs to a different campus.");

        target.Campus = campus;
        target.CampusId = campus?.Id;
        target.Department = department;
        target.DepartmentId = department?.Id;
        target.ClearanceOffice = office;
        db.AuditEvents.Add(new AuditEvent
        {
            InstitutionId = institutionId,
            ActorUserId = await GetUserIdAsync(user, institutionId, cancellationToken),
            Action = "user.scope.updated",
            EntityType = "User",
            EntityPublicId = target.PublicId,
            Details = $"Campus: {campus?.Name ?? "All"}; department: {department?.Name ?? "All"}; clearance office: {office ?? "Unassigned"}.",
        });
        await db.SaveChangesAsync(cancellationToken);
        return ToUser(target);
    }

    private static AdminUserResponse ToUser(User user) => new(user.PublicId, user.DisplayName, user.Email, user.Role, user.IsActive,
        user.MfaEnabled, user.Campus?.PublicId, user.Department?.PublicId, user.ClearanceOffice);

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
                skipped.Add("A row is missing one or more of the four required fields.");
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
        "student",
        "applicant",
    ];

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");

    private async Task<long?> GetUserIdAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? await db.Users.Where(item => item.PublicId == publicId && item.InstitutionId == institutionId).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            : null;
}
