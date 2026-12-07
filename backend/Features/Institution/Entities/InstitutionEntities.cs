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
