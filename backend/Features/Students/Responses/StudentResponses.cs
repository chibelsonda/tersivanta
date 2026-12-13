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

public sealed record StudentDirectoryOption(Guid PublicId, string Label);

public sealed record StudentDirectoryOptions(
    IReadOnlyList<StudentDirectoryOption> Campuses,
    IReadOnlyList<StudentDirectoryOption> Programs,
    IReadOnlyList<string> Statuses);

public sealed record CreatedStudentResponse(Guid PublicId);

public sealed record StudentMovementResponse(Guid PublicId, string PreviousCampus, string PreviousProgram, string Campus, string Program, string Reason, DateTime EffectiveAt);
public sealed record SubjectCreditResponse(Guid PublicId, string Code, string Title, string Origin, string Reference, decimal Units, DateTime CreditedAt);
public sealed record StudentAcademicHistoryResponse(IReadOnlyList<StudentMovementResponse> Movements, IReadOnlyList<SubjectCreditResponse> Credits, IReadOnlyList<StudentDirectoryOption> Subjects);
