namespace Tersivanta.Api.Features.Administration.Responses;

public sealed record AdminUserResponse(
    Guid PublicId,
    string DisplayName,
    string Email,
    string Role,
    bool IsActive,
    bool MfaEnabled,
    Guid? CampusPublicId,
    Guid? DepartmentPublicId,
    string? ClearanceOffice);

public sealed record ProvisionedUserResponse(
    Guid PublicId,
    string DisplayName,
    string Email,
    string Role,
    bool IsActive);

public sealed record ProvisionUsersResponse(
    IReadOnlyList<ProvisionedUserResponse> Created,
    IReadOnlyList<string> Skipped);

public sealed record MfaPolicyResponse(bool Required, int ActiveUsersWithoutMfa);

public sealed record AuditEventResponse(
    Guid PublicId,
    string Action,
    string EntityType,
    Guid? EntityPublicId,
    string Details,
    string Actor,
    DateTime OccurredAtUtc);

public sealed record AccessScopeOption(Guid PublicId, string Name);

public sealed record AdministrationOverviewResponse(
    IReadOnlyList<string> Roles,
    IReadOnlyList<AdminUserResponse> Users,
    IReadOnlyList<AuditEventResponse> AuditEvents,
    MfaPolicyResponse MfaPolicy,
    IReadOnlyList<AccessScopeOption> Campuses,
    IReadOnlyList<AccessScopeOption> Departments);

public sealed record PortalPolicyResponse(bool AllowApplicantRegistration, bool AllowSelfEnrollment);
