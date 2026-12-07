namespace Tersivanta.Api.Features.Administration.Responses;

public sealed record AdminUserResponse(
    Guid PublicId,
    string DisplayName,
    string Email,
    string Role,
    bool IsActive);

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
    IReadOnlyList<AuditEventResponse> AuditEvents);
