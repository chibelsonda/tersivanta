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

public sealed record EnrollmentItemResponse(Guid PublicId, Guid OfferingPublicId, string? Section, decimal Units);

public sealed record EnrollmentValidationIssue(string Code, string Message);

public sealed record EnrollmentValidationResponse(
    Guid EnrollmentPublicId,
    bool IsValid,
    decimal TotalUnits,
    IReadOnlyList<EnrollmentValidationIssue> Issues);

public sealed record EnrollmentResponse(
    Guid PublicId,
    string Status,
    string Student,
    string StudentNumber,
    string AcademicTerm,
    decimal TotalUnits,
    IReadOnlyList<EnrollmentItemResponse> Items);
