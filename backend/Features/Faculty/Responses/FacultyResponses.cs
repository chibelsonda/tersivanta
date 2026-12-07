namespace Tersivanta.Api.Features.Faculty.Responses;

public sealed record FacultyOptionResponse(Guid PublicId, string EmployeeNumber, string DisplayName, string Department, decimal AssignedUnits, decimal WorkloadLimitUnits);

public sealed record GradingTermResponse(Guid PublicId, string Label);

public sealed record GradebookStudentResponse(
    Guid StudentPublicId,
    string StudentNumber,
    string StudentName,
    Guid? GradePublicId,
    decimal? Grade,
    string Status,
    string Remarks);

public sealed record GradingOfferingResponse(
    Guid PublicId,
    string SubjectCode,
    string SubjectTitle,
    string Section,
    Guid? FacultyPublicId,
    string FacultyName,
    string GradeStatus,
    IReadOnlyList<GradebookStudentResponse> Students);

public sealed record GradeCorrectionResponse(
    Guid PublicId,
    Guid OfferingPublicId,
    Guid StudentPublicId,
    string StudentName,
    string SubjectCode,
    decimal CurrentGrade,
    decimal ProposedGrade,
    string ProposedRemarks,
    string Reason,
    string Status,
    DateTime RequestedAt,
    string? DecisionReason);

public sealed record GradingOverviewResponse(
    GradingTermResponse? Term,
    IReadOnlyList<FacultyOptionResponse> Faculty,
    IReadOnlyList<GradingOfferingResponse> Offerings,
    IReadOnlyList<GradeCorrectionResponse> Corrections);

public sealed record GradeRecordResponse(
    Guid PublicId,
    Guid StudentPublicId,
    decimal Grade,
    string Status,
    string Remarks);

public sealed record GradingActionResponse(Guid OfferingPublicId, string Status);
