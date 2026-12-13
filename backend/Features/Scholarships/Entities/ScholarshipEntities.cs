using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Scholarships.Entities;

public sealed class ScholarshipProgram : EntityBase
{
    public long InstitutionId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string BenefitDescription { get; set; } = "";
    public decimal MaxAward { get; set; }
    public bool AllowStacking { get; set; }
    public bool IsActive { get; set; } = true;
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
}

public sealed class ScholarshipApplication : EntityBase
{
    public long StudentId { get; set; }
    public long ScholarshipProgramId { get; set; }
    public long? PolicyVersionId { get; set; }
    public ScholarshipPolicyVersion? PolicyVersion { get; set; }
    public bool IsRenewal { get; set; }
    public long AcademicTermId { get; set; }
    public string Status { get; set; } = "Submitted";
    public string Notes { get; set; } = "";
    public string? DecisionReason { get; set; }
    public DateTime AppliedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAtUtc { get; set; }
    public Student? Student { get; set; }
    public ScholarshipProgram? ScholarshipProgram { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public ScholarshipAward? Award { get; set; }
}

public sealed class ScholarshipAward : EntityBase
{
    public long ScholarshipApplicationId { get; set; }
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime AwardedAtUtc { get; set; } = DateTime.UtcNow;
    public ScholarshipApplication? ScholarshipApplication { get; set; }
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public ICollection<ScholarshipAllocation> Allocations { get; set; } = [];
}

public sealed class ScholarshipAllocation : EntityBase
{
    public long ScholarshipAwardId { get; set; }
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public decimal Amount { get; set; }
    public required string AllocationType { get; set; }
    public required string Reference { get; set; }
    public required string IdempotencyKey { get; set; }
    public DateTime AllocatedAtUtc { get; set; } = DateTime.UtcNow;
    public ScholarshipAward? ScholarshipAward { get; set; }
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
}

public sealed class ScholarshipPolicyVersion : EntityBase
{
    public long ScholarshipProgramId { get; set; }
    public int Version { get; set; }
    public decimal MaximumAward { get; set; }
    public bool AllowStacking { get; set; }
    public bool CoversTuition { get; set; }
    public bool CoversStipend { get; set; }
    public bool AllowRenewal { get; set; }
    public decimal? QualifyingGrade { get; set; }
    public ScholarshipProgram? ScholarshipProgram { get; set; }
}
