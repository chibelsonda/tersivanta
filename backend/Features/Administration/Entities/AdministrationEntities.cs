using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Administration.Entities;

public sealed class AuditEvent : EntityBase
{
    public long InstitutionId { get; set; }
    public long? ActorUserId { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public Guid? EntityPublicId { get; set; }
    public string Details { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public Tersivanta.Api.Features.Identity.Entities.User? ActorUser { get; set; }
}
