using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Graduation.Entities;

public sealed class NstpRecord : EntityBase
{
    public long InstitutionId { get; set; }
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public required string Component { get; set; }
    public decimal Units { get; set; }
    public string Status { get; set; } = "In progress";
    public string Notes { get; set; } = "";
    public DateTime? CompletedAtUtc { get; set; }
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
}

public sealed class GraduationEvaluation : EntityBase
{
    public long InstitutionId { get; set; }
    public long StudentId { get; set; }
    public long ProgramId { get; set; }
    public string Status { get; set; } = "Deficient";
    public decimal RequiredUnits { get; set; }
    public decimal EarnedUnits { get; set; }
    public decimal NstpUnits { get; set; }
    public decimal? WeightedAverage { get; set; }
    public bool HonorsEligible { get; set; }
    public decimal? HonorsThreshold { get; set; }
    public string Deficiencies { get; set; } = "";
    public DateTime EvaluatedAtUtc { get; set; } = DateTime.UtcNow;
    public long? EvaluatedByUserId { get; set; }
    public Student? Student { get; set; }
    public AcademicProgram? Program { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public Tersivanta.Api.Features.Identity.Entities.User? EvaluatedByUser { get; set; }
    public ICollection<GraduationApproval> Approvals { get; set; } = [];
}

public sealed class GraduationApproval : EntityBase
{
    public long InstitutionId { get; set; }
    public long GraduationEvaluationId { get; set; }
    public long StudentId { get; set; }
    public long RequestedByUserId { get; set; }
    public long? ReviewedByUserId { get; set; }
    public string Status { get; set; } = "Pending";
    public string Notes { get; set; } = "";
    public string? DecisionReason { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
    public GraduationEvaluation? GraduationEvaluation { get; set; }
    public Student? Student { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public Tersivanta.Api.Features.Identity.Entities.User? RequestedByUser { get; set; }
    public Tersivanta.Api.Features.Identity.Entities.User? ReviewedByUser { get; set; }
}
