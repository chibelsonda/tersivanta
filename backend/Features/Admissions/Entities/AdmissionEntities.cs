using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Admissions.Entities;

public sealed class Applicant : EntityBase
{
    public long InstitutionId { get; set; }
    public long? AccountId { get; set; }
    public Identity.Entities.User? Account { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string Phone { get; set; } = "";
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
}

public sealed class AdmissionApplication : EntityBase
{
    public static IReadOnlyList<string> ApplicantTypes { get; } = ["Freshman", "Transferee", "Returning", "Graduate"];

    public long ApplicantId { get; set; }
    public long? AcademicTermId { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public long ProgramId { get; set; }
    public long CampusId { get; set; }
    public required string ApplicationNumber { get; set; }
    public string Type { get; set; } = "Freshman";
    public string Status { get; set; } = "For review";
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public long? ConvertedStudentId { get; set; }
    public Guid? RecommendedByPublicId { get; set; }
    public DateTime? RecommendedAtUtc { get; set; }
    public Applicant? Applicant { get; set; }
    public AcademicProgram? Program { get; set; }
    public Campus? Campus { get; set; }
    public Student? ConvertedStudent { get; set; }
    public ICollection<ApplicationRequirement> Requirements { get; set; } = [];
    public ICollection<AdmissionDecision> Decisions { get; set; } = [];
    public ICollection<AdmissionDocument> Documents { get; set; } = [];
    public ICollection<AdmissionExam> Exams { get; set; } = [];
    public ICollection<AdmissionInterview> Interviews { get; set; } = [];

    public void ClearAcceptanceRecommendation()
    {
        RecommendedByPublicId = null;
        RecommendedAtUtc = null;
    }
}

public sealed class AdmissionDocument : EntityBase
{
    public long AdmissionApplicationId { get; set; }
    public required string DocumentType { get; set; }
    public required string FileName { get; set; }
    public string? ContentType { get; set; }
    public byte[]? Content { get; set; }
    public string Status { get; set; } = "Submitted";
    public string Notes { get; set; } = "";
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? VerifiedAtUtc { get; set; }
    public AdmissionApplication? AdmissionApplication { get; set; }
}

public sealed class AdmissionExam : EntityBase
{
    public long AdmissionApplicationId { get; set; }
    public required string ExamType { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public string Status { get; set; } = "Scheduled";
    public decimal? Score { get; set; }
    public string Notes { get; set; } = "";
    public DateTime? CompletedAtUtc { get; set; }
    public AdmissionApplication? AdmissionApplication { get; set; }
}

public sealed class AdmissionInterview : EntityBase
{
    public long AdmissionApplicationId { get; set; }
    public required string Interviewer { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public string Status { get; set; } = "Scheduled";
    public int? Rating { get; set; }
    public string Notes { get; set; } = "";
    public DateTime? CompletedAtUtc { get; set; }
    public AdmissionApplication? AdmissionApplication { get; set; }
}

public sealed class AdmissionRequirement : EntityBase
{
    public long InstitutionId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool IsRequired { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public string? ApplicantType { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
}

public sealed class ApplicationRequirement : EntityBase
{
    public long AdmissionApplicationId { get; set; }
    public long AdmissionRequirementId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public bool IsRequired { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? VerifiedAtUtc { get; set; }
    public long? EvidenceDocumentId { get; set; }
    public string? VerificationNote { get; set; }
    public AdmissionApplication? AdmissionApplication { get; set; }
    public AdmissionRequirement? AdmissionRequirement { get; set; }
    public AdmissionDocument? EvidenceDocument { get; set; }
}

public sealed class AdmissionQuota : EntityBase
{
    public long AcademicTermId { get; set; }
    public long CampusId { get; set; }
    public long ProgramId { get; set; }
    public int? SeatLimit { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public Campus? Campus { get; set; }
    public AcademicProgram? Program { get; set; }
}

public sealed class AdmissionDecision : EntityBase
{
    public long AdmissionApplicationId { get; set; }
    public required string Decision { get; set; }
    public string? Reason { get; set; }
    public DateTime DecidedAtUtc { get; set; } = DateTime.UtcNow;
    public AdmissionApplication? AdmissionApplication { get; set; }
}
