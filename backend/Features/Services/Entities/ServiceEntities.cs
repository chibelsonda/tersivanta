using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Services.Entities;

public sealed class ServiceRequest : EntityBase
{
    public long InstitutionId { get; set; }
    public long StudentId { get; set; }
    public required string ServiceType { get; set; }
    public required string Description { get; set; }
    public string Status { get; set; } = "Requested";
    public string Notes { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
    public long? HandledByUserId { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public Student? Student { get; set; }
    public Tersivanta.Api.Features.Identity.Entities.User? HandledByUser { get; set; }
}

public sealed class Clearance : EntityBase
{
    public long InstitutionId { get; set; }
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public required string Office { get; set; }
    public string Status { get; set; } = "Pending";
    public string Notes { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClearedAtUtc { get; set; }
    public long? ClearedByUserId { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public Tersivanta.Api.Features.Identity.Entities.User? ClearedByUser { get; set; }
}

public sealed class ServiceAnnouncement : EntityBase
{
    public long InstitutionId { get; set; }
    public long? CreatedByUserId { get; set; }
    public required string Title { get; set; }
    public required string Message { get; set; }
    public string Audience { get; set; } = "All students";
    public string Status { get; set; } = "Draft";
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public Tersivanta.Api.Features.Identity.Entities.User? CreatedByUser { get; set; }
}
