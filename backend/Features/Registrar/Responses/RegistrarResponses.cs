namespace Tersivanta.Api.Features.Registrar.Responses;

public sealed record DocumentRequestResponse(
    Guid PublicId,
    Guid StudentPublicId,
    string StudentNumber,
    string StudentName,
    string DocumentType,
    string Purpose,
    string Status,
    string Notes,
    DateTime RequestedAtUtc,
    DateTime? IssuedAtUtc,
    bool DownloadAvailable);

public sealed record DocumentDownloadResponse(
    Guid PublicId,
    string FileName,
    string ContentType,
    string ContentBase64);

public sealed record DocumentRequestOverviewResponse(
    int RequestedCount,
    int IssuedCount,
    IReadOnlyList<DocumentRequestResponse> Requests);
