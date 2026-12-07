namespace Tersivanta.Api.Features.Administration.Responses;

public sealed record AdminUserResponse(
    Guid PublicId,
    string DisplayName,
    string Email,
    string Role,
    bool IsActive,
    bool MfaEnabled);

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

public sealed record AdministrationOverviewResponse(
    IReadOnlyList<string> Roles,
    IReadOnlyList<AdminUserResponse> Users,
    IReadOnlyList<AuditEventResponse> AuditEvents,
    MfaPolicyResponse MfaPolicy);
