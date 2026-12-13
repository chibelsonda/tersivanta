namespace Tersivanta.Api.Features.Scholarships.Responses;

public sealed record ScholarshipTermResponse(Guid PublicId, string Label);

public sealed record ScholarshipProgramResponse(Guid PublicId, string Code, string Name, string BenefitDescription, decimal MaxAward, bool AllowStacking);

public sealed record ScholarshipApplicationResponse(
    Guid PublicId,
    string StudentName,
    string StudentNumber,
    string Program,
    string ScholarshipProgram,
    string Status,
    decimal? AwardAmount,
    decimal AllocatedAmount,
    decimal RemainingAmount,
    string? DecisionReason,
    DateTime AppliedAt,
    bool HasConfirmedEnrollment);

public sealed record ScholarshipAllocationResponse(
    Guid PublicId,
    decimal Amount,
    string AllocationType,
    string Reference,
    DateTime AllocatedAt);

public sealed record ScholarshipOverviewResponse(
    ScholarshipTermResponse? Term,
    IReadOnlyList<ScholarshipProgramResponse> Programs,
    IReadOnlyList<ScholarshipApplicationResponse> Applications);

public sealed record ScholarshipCandidate(Guid PublicId, string Label);
public sealed record ScholarshipPolicyResponse(Guid PublicId, int Version, decimal MaximumAward, bool AllowStacking, bool CoversTuition,
    bool CoversStipend, bool AllowRenewal, decimal? QualifyingGrade);
