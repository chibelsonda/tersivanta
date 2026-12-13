namespace Tersivanta.Api.Features.Institution.Entities;

public abstract class EntityBase
{
    public long Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Institution : EntityBase
{
    public required string Name { get; set; }
    public string Type { get; set; } = "Private University";
    public bool RequireMfa { get; set; }
    public bool AllowApplicantRegistration { get; set; }
    public bool AllowSelfEnrollment { get; set; }
    public bool RequireAdmissionRecommendation { get; set; }
    public bool RequireIndependentEnrollmentConfirmation { get; set; }
    public decimal GradeMinimum { get; set; }
    public decimal GradeMaximum { get; set; } = 100;
    public decimal PassingGrade { get; set; } = 75;
    public bool LowerGradesAreBetter { get; set; }
    public decimal MaximumEnrollmentUnits { get; set; } = 30;
    public decimal RequiredNstpUnits { get; set; } = 2;
    public bool RequireGraduationClearance { get; set; } = true;
    public decimal? HonorsGrade { get; set; }

    public bool IsPassing(decimal grade) => LowerGradesAreBetter ? grade <= PassingGrade : grade >= PassingGrade;
    public ICollection<Campus> Campuses { get; set; } = [];
}

public sealed class Campus : EntityBase
{
    public long InstitutionId { get; set; }
    public required string Name { get; set; }
    public required string Code { get; set; }
    public Institution? Institution { get; set; }
}

public sealed class AcademicTerm : EntityBase
{
    public long InstitutionId { get; set; }
    public required string Code { get; set; }
    public required string Label { get; set; }
    public bool IsCurrent { get; set; }
    public Institution? Institution { get; set; }
}

public sealed class College : EntityBase
{
    public long InstitutionId { get; set; }
    public long? CampusId { get; set; }
    public required string Name { get; set; }
    public required string Code { get; set; }
    public Institution? Institution { get; set; }
    public Campus? Campus { get; set; }
}

public sealed class Department : EntityBase
{
    public long InstitutionId { get; set; }
    public long? CollegeId { get; set; }
    public required string Name { get; set; }
    public required string Code { get; set; }
    public Institution? Institution { get; set; }
    public College? College { get; set; }
}
