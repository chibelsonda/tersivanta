using Tersivanta.Api.Features.Identity.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Registrar.Entities;

public sealed class DocumentRequest : Tersivanta.Api.Features.Institution.Entities.EntityBase
{
    public long InstitutionId { get; set; }
    public long StudentId { get; set; }
    public string DocumentType { get; set; } = "Certificate of enrollment";
    public string Purpose { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public string Notes { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? IssuedAtUtc { get; set; }
    public long? IssuedByUserId { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public byte[]? Content { get; set; }
    public Student? Student { get; set; }
    public User? IssuedByUser { get; set; }
}
