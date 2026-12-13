namespace Tersivanta.Api.Features.Finance.Responses;

public sealed record FinanceTermResponse(Guid PublicId, string Label);

public sealed record FinanceTotalsResponse(decimal Assessed, decimal Paid, decimal Outstanding);

public sealed record FinanceAccountResponse(
    Guid StudentPublicId,
    string StudentNumber,
    string StudentName,
    string Program,
    decimal TotalUnits,
    decimal Assessed,
    decimal Paid,
    decimal Outstanding,
    string Status);

public sealed record FinanceOverviewResponse(
    FinanceTermResponse? Term,
    FinanceTotalsResponse Totals,
    IReadOnlyList<FinanceAccountResponse> Accounts);

public sealed record FinanceAssessmentResponse(
    Guid PublicId,
    string StudentName,
    string StudentNumber,
    string AcademicTerm,
    decimal TotalUnits,
    decimal TotalAmount,
    decimal Paid,
    decimal Outstanding,
    string Status);

public sealed record FinanceLedgerEntryResponse(
    Guid PublicId,
    DateTime PostedAt,
    string EntryType,
    string Description,
    string Reference,
    decimal Amount);

public sealed record FinancePaymentTransactionResponse(
    Guid PublicId,
    string Provider,
    string ExternalPaymentId,
    decimal Amount,
    string Currency,
    string Status,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? CompletedAt);

public sealed record FinanceAccountDetailResponse(
    FinanceAssessmentResponse? Assessment,
    IReadOnlyList<FinanceLedgerEntryResponse> LedgerEntries,
    IReadOnlyList<FinancePaymentTransactionResponse> PaymentTransactions,
    IReadOnlyList<AssessmentInstallmentResponse> Installments);

public sealed record TuitionFeeScheduleResponse(Guid PublicId, Guid? ProgramPublicId, string? Program, decimal TuitionPerUnit, decimal FixedTuition, decimal MiscellaneousFee);
public sealed record TuitionEstimateResponse(decimal Units, decimal Tuition, decimal MiscellaneousFee, decimal Total);

public sealed record TuitionProgramResponse(Guid PublicId, string Label);

public sealed record AssessmentInstallmentResponse(int Sequence, DateOnly DueOn, decimal Amount, decimal Outstanding);
public sealed record PaymentReceiptResponse(Guid PublicId, string Institution, string Student, string StudentNumber, string Term, string Reference, decimal Amount, DateTime PostedAt);
