using Tersivanta.Api.Features.Finance.Responses;
using Tersivanta.Api.Features.Admissions.Responses;

namespace Tersivanta.Api.Features.Portals.Responses;

public sealed record PortalOption(Guid PublicId, string Label);
public sealed record StudentPortalResponse(
    Guid PublicId, string StudentNumber, string Name, string Program, string Campus, string YearLevel, bool SelfEnrollment,
    IReadOnlyList<StudentPortalEnrollment> Enrollments, IReadOnlyList<StudentPortalGrade> Grades, IReadOnlyList<StudentPortalStatement> Statements,
    IReadOnlyList<StudentPortalNotice> Notices, IReadOnlyList<StudentPortalStatus> Clearances, IReadOnlyList<StudentPortalStatus> DocumentRequests,
    IReadOnlyList<StudentPortalStatus> Scholarships);
public sealed record StudentPortalEnrollment(Guid PublicId, string Term, string Status, decimal Units, IReadOnlyList<StudentPortalClass> Classes);
public sealed record StudentPortalClass(string Subject, string Section, string Days, TimeSpan? Start, TimeSpan? End, string Room);
public sealed record StudentPortalGrade(string Subject, string Term, decimal Grade, string Remarks);
public sealed record StudentPortalStatement(Guid AcademicTermPublicId, string Term, decimal Assessed, decimal Balance,
    IReadOnlyList<StudentPortalEntry> Entries, IReadOnlyList<AssessmentInstallmentResponse> Installments);
public sealed record StudentPortalEntry(Guid PublicId, DateTime Date, string Type, string Description, decimal Amount);
public sealed record StudentPortalStatus(string Label, string Status);
public sealed record StudentPortalNotice(string Title, string Message, DateTime? PublishedAt);
public sealed record ApplicantPortalResponse(
    string Institution, IReadOnlyList<PortalOption> Campuses, IReadOnlyList<PortalOption> Programs,
    IReadOnlyList<AdmissionListItemResponse> Applications, bool CanApply);
