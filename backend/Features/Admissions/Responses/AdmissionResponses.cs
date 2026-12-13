namespace Tersivanta.Api.Features.Admissions.Responses;

public sealed record AdmissionListItemResponse(
    Guid PublicId,
    string ApplicantName,
    string ApplicationNumber,
    string Program,
    string Type,
    DateTime SubmittedAt,
    string Status);

public sealed record AdmissionRequirementResponse(
    Guid PublicId,
    string Code,
    string Name,
    bool IsRequired,
    string Status,
    DateTime? VerifiedAt);

public sealed record AdmissionDocumentResponse(
    Guid PublicId,
    string DocumentType,
    string FileName,
    string Status,
    string Notes,
    DateTime SubmittedAtUtc,
    DateTime? VerifiedAtUtc,
    bool HasContent);

public sealed record AdmissionExamResponse(
    Guid PublicId,
    string ExamType,
    DateTime ScheduledAtUtc,
    string Status,
    decimal? Score,
    string Notes,
    DateTime? CompletedAtUtc);

public sealed record AdmissionInterviewResponse(
    Guid PublicId,
    string Interviewer,
    DateTime ScheduledAtUtc,
    string Status,
    int? Rating,
    string Notes,
    DateTime? CompletedAtUtc);

public sealed record AdmissionDetailResponse(
    Guid PublicId,
    string ApplicationNumber,
    string ApplicantName,
    string Email,
    string Phone,
    string Program,
    string Campus,
    string Type,
    DateTime SubmittedAt,
    string Status,
    bool Converted,
    IReadOnlyList<AdmissionRequirementResponse> Requirements,
    IReadOnlyList<AdmissionDocumentResponse> Documents,
    IReadOnlyList<AdmissionExamResponse> Exams,
    IReadOnlyList<AdmissionInterviewResponse> Interviews);

public sealed record PrivateAdmissionFile(string FileName, string ContentType, byte[] Content);

public sealed record ApplicantApplicationResponse(
    Guid PublicId, string ApplicationNumber, string Status,
    IReadOnlyList<ApplicantRequirementStatus> Requirements,
    IReadOnlyList<ApplicantFileStatus> Documents,
    IReadOnlyList<ApplicantAppointment> Appointments);

public sealed record ApplicantRequirementStatus(string Name, bool Required, string Status);
public sealed record ApplicantFileStatus(Guid PublicId, string Name, string Status, bool HasContent);
public sealed record ApplicantAppointment(string Type, DateTime ScheduledAt, string Status);
