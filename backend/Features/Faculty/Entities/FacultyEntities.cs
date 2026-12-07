using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Enrollments.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;
using Tersivanta.Api.Features.Identity.Entities;

namespace Tersivanta.Api.Features.Faculty.Entities;

public sealed class FacultyMember : EntityBase
{
    public long InstitutionId { get; set; }
    public required string EmployeeNumber { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string Department { get; set; } = "Academic Affairs";
    public string Status { get; set; } = "Active";
    public decimal WorkloadLimitUnits { get; set; } = 18;
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public ICollection<FacultyAssignment> Assignments { get; set; } = [];
}

public sealed class FacultyAssignment : EntityBase
{
    public long FacultyMemberId { get; set; }
    public long ClassOfferingId { get; set; }
    public FacultyMember? FacultyMember { get; set; }
    public ClassOffering? ClassOffering { get; set; }
}

public sealed class GradeRecord : EntityBase
{
    public long EnrollmentItemId { get; set; }
    public long ClassOfferingId { get; set; }
    public long StudentId { get; set; }
    public decimal? Grade { get; set; }
    public string Status { get; set; } = "Draft";
    public string Remarks { get; set; } = "";
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public EnrollmentItem? EnrollmentItem { get; set; }
    public ClassOffering? ClassOffering { get; set; }
    public Student? Student { get; set; }
}

public sealed class GradeCorrection : EntityBase
{
    public long GradeRecordId { get; set; }
    public long RequestedByUserId { get; set; }
    public long? ReviewedByUserId { get; set; }
    public decimal ProposedGrade { get; set; }
    public string ProposedRemarks { get; set; } = "";
    public required string Reason { get; set; }
    public string Status { get; set; } = "Pending";
    public string? DecisionReason { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
    public GradeRecord? GradeRecord { get; set; }
    public User? RequestedByUser { get; set; }
    public User? ReviewedByUser { get; set; }
}
