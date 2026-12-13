using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Finance.Entities;

public sealed class Assessment : EntityBase
{
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? AssessedUnits { get; set; }
    public decimal? TuitionPerUnit { get; set; }
    public decimal? FixedTuition { get; set; }
    public decimal? MiscellaneousFee { get; set; }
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
    public long? CorrectsPaymentId { get; set; }
    public LedgerEntry? CorrectsPayment { get; set; }
    public long? PaymentMethodId { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public string? PaymentMethodName { get; set; }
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
    public bool? HostedCheckoutLiveMode { get; set; }
    public string? HostedCheckoutUrl { get; set; }
    public string? HostedCheckoutReturnUrl { get; set; }
    public string[]? HostedCheckoutMethods { get; set; }
    public string? HostedCheckoutKeyFingerprint { get; set; }
    public string? ProviderPaymentId { get; set; }
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
}

public sealed class TuitionFeeSchedule : EntityBase
{
    public long AcademicTermId { get; set; }
    public long? ProgramId { get; set; }
    public decimal TuitionPerUnit { get; set; }
    public decimal FixedTuition { get; set; }
    public decimal MiscellaneousFee { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public Academic.Entities.AcademicProgram? Program { get; set; }

    public decimal Calculate(decimal units) => decimal.Round(units * TuitionPerUnit + FixedTuition + MiscellaneousFee, 2, MidpointRounding.AwayFromZero);
}

public sealed class AssessmentInstallment : EntityBase
{
    public long AssessmentId { get; set; }
    public int Sequence { get; set; }
    public DateOnly DueOn { get; set; }
    public decimal Amount { get; set; }
    public Assessment? Assessment { get; set; }
}
