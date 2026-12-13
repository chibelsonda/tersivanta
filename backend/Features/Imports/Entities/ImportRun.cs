using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Imports.Entities;

public sealed class ImportRun : EntityBase
{
    public long InstitutionId { get; set; }
    public Guid ActorPublicId { get; set; }
    public required string Dataset { get; set; }
    public required string FileHash { get; set; }
    public int ImportedRows { get; set; }
}
