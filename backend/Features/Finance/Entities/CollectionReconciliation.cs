using Tersivanta.Api.Features.Identity.Entities;
using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Finance.Entities;

public sealed class CollectionReconciliation : EntityBase
{
    public long InstitutionId { get; set; }
    public long? CampusId { get; set; }
    public long? DepartmentId { get; set; }
    public DateOnly Date { get; set; }
    public int Revision { get; set; }
    public long RecordedByUserId { get; set; }
    public required string RecordedByName { get; set; }
    public required string SnapshotToken { get; set; }
    public long EntryCount { get; set; }
    public decimal LedgerPayments { get; set; }
    public decimal LedgerRefunds { get; set; }
    public decimal LedgerReversals { get; set; }
    public decimal VerifiedNet { get; set; }
    public required string SourceReference { get; set; }
    public string? Notes { get; set; }
    public Institution.Entities.Institution? Institution { get; set; }
    public Campus? Campus { get; set; }
    public Department? Department { get; set; }
    public User? RecordedBy { get; set; }
}
