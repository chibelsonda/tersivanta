using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Finance.Entities;

public sealed class Assessment : EntityBase
{
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Open";
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
}

public sealed class LedgerEntry : EntityBase
{
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public decimal Amount { get; set; }
    public required string EntryType { get; set; }
    public required string Description { get; set; }
    public required string IdempotencyKey { get; set; }
    public string Reference { get; set; } = "";
    public DateTime PostedAtUtc { get; set; } = DateTime.UtcNow;
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
}

public sealed class PaymentTransaction : EntityBase
{
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public required string Provider { get; set; }
    public required string ExternalPaymentId { get; set; }
    public required string IdempotencyKey { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "PHP";
    public string Status { get; set; } = "Pending";
    public string? FailureReason { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
}
