namespace Tersivanta.Api.Features.Graduation.Responses;

public sealed record NstpRecordResponse(
    Guid PublicId,
    Guid StudentPublicId,
    Guid AcademicTermPublicId,
    string AcademicTerm,
    string Component,
    decimal Units,
    string Status,
    string Notes,
    DateTime? CompletedAtUtc);

public sealed record GraduationEvaluationResponse(
    Guid PublicId,
    Guid StudentPublicId,
    string StudentNumber,
    string StudentName,
    string Program,
    string Status,
    decimal RequiredUnits,
    decimal EarnedUnits,
    decimal NstpUnits,
    IReadOnlyList<string> Deficiencies,
    DateTime EvaluatedAtUtc,
    decimal? WeightedAverage,
    bool HonorsEligible);

public sealed record GraduationApprovalResponse(
    Guid PublicId,
    string Status,
    string Notes,
    string? DecisionReason,
    DateTime RequestedAtUtc,
    DateTime? ReviewedAtUtc);

public sealed record GraduationStudentResponse(
    Guid StudentPublicId,
    string StudentNumber,
    string StudentName,
    string Program,
    string YearLevel,
    IReadOnlyList<NstpRecordResponse> NstpRecords,
    GraduationEvaluationResponse? Evaluation,
    GraduationApprovalResponse? Approval);

public sealed record GraduationOverviewResponse(
    string? CurrentTerm,
    IReadOnlyList<GraduationStudentResponse> Students);
