namespace Tersivanta.Api.Features.Services.Responses;

public sealed record ServiceStudentResponse(Guid PublicId, string StudentNumber, string StudentName);

public sealed record ServiceRequestResponse(
    Guid PublicId,
    Guid StudentPublicId,
    string StudentNumber,
    string StudentName,
    string ServiceType,
    string Description,
    string Status,
    string Notes,
    DateTime RequestedAtUtc,
    DateTime? ResolvedAtUtc);

public sealed record ClearanceResponse(
    Guid PublicId,
    Guid StudentPublicId,
    string StudentNumber,
    string StudentName,
    Guid AcademicTermPublicId,
    string AcademicTerm,
    string Office,
    string Status,
    string Notes,
    DateTime RequestedAtUtc,
    DateTime? ClearedAtUtc);

public sealed record ServiceAnnouncementResponse(
    Guid PublicId,
    string Title,
    string Message,
    string Audience,
    string Status,
    DateTime? PublishedAtUtc,
    DateTime? ExpiresAtUtc);

public sealed record ServiceOverviewResponse(
    string? CurrentTerm,
    IReadOnlyList<ServiceStudentResponse> Students,
    IReadOnlyList<ServiceRequestResponse> Requests,
    IReadOnlyList<ClearanceResponse> Clearances,
    IReadOnlyList<ServiceAnnouncementResponse> Announcements);
