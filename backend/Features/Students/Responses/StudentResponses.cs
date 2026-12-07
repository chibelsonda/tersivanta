namespace Tersivanta.Api.Features.Students.Responses;

public sealed record StudentListItemResponse(
    Guid PublicId,
    string StudentNumber,
    string Name,
    string Program,
    string YearLevel,
    string Status,
    string Campus,
    string Email);

public sealed record StudentResponse(
    Guid PublicId,
    string StudentNumber,
    string Name,
    string Program,
    string YearLevel,
    string Status,
    string Campus,
    string Email,
    IReadOnlyList<StudentAdmissionHistoryResponse> AdmissionHistory,
    IReadOnlyList<StudentEnrollmentHistoryResponse> EnrollmentHistory);

public sealed record StudentAdmissionHistoryResponse(
    Guid PublicId,
    string ApplicationNumber,
    string Program,
    string Status,
    DateTime SubmittedAt,
    string? LatestDecision);

public sealed record StudentEnrollmentHistoryResponse(
    Guid PublicId,
    string AcademicTerm,
    string Status,
    decimal TotalUnits,
    int ItemCount);
