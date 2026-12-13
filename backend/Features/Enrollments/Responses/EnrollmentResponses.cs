using Tersivanta.Api.Features.Finance.Responses;

namespace Tersivanta.Api.Features.Enrollments.Responses;

public sealed record EnrollmentTermResponse(Guid PublicId, string Label);

public sealed record EnrollmentStudentOptionResponse(Guid PublicId, string StudentNumber, string Name, string Program);

public sealed record EnrollmentOfferingResponse(
    Guid PublicId,
    string Section,
    string SubjectCode,
    string SubjectTitle,
    decimal Units,
    int Capacity,
    int AvailableSeats,
    string MeetingDays,
    TimeSpan? StartTime,
    TimeSpan? EndTime,
    string RoomCode,
    string InstructorName);

public sealed record EnrollmentOptionsResponse(
    EnrollmentTermResponse? Term,
    IReadOnlyList<EnrollmentStudentOptionResponse> Students,
    IReadOnlyList<EnrollmentOfferingResponse> Offerings);

public sealed record EnrollmentReviewResponse(Guid PublicId, Guid StudentPublicId, string StudentName, string StudentNumber, string Status);

public sealed record EnrollmentItemResponse(Guid PublicId, Guid OfferingPublicId, string? Section, decimal Units, string? SubjectCode);

public sealed record EnrollmentValidationIssue(string Code, string Message);

public sealed record EnrollmentValidationResponse(
    Guid EnrollmentPublicId,
    bool IsValid,
    decimal TotalUnits,
    IReadOnlyList<EnrollmentValidationIssue> Issues,
    TuitionEstimateResponse? Estimate = null);

public sealed record EnrollmentResponse(
    Guid PublicId,
    string Status,
    string Student,
    string StudentNumber,
    string AcademicTerm,
    decimal TotalUnits,
    IReadOnlyList<EnrollmentItemResponse> Items,
    bool ApprovedByCurrentUser);

public sealed record EnrollmentWaitlistResponse(Guid OfferingPublicId, int Position, string Section);
public sealed record EnrollmentAmendmentResponse(Guid PublicId, string Reason, decimal PreviousUnits, decimal CurrentUnits,
    decimal? PreviousAssessment, decimal? CurrentAssessment, DateTime CreatedAtUtc);
