using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Responses;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class FinanceService(AppDbContext db, TuitionScheduleService tuitionSchedules, InstallmentService installments, IConfiguration configuration,
    IHostEnvironment environment, NotificationService notifications, PaymentMethodService paymentMethods)
{
    public async Task<FinanceOverviewResponse> GetOverviewAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.AsNoTracking()
            .Where(item => item.IsCurrent && item.InstitutionId == institutionId)
            .Select(item => new FinanceTermResponse(item.PublicId, item.Label))
            .SingleOrDefaultAsync(cancellationToken);

        if (term is null)
        {
            return new(null, new(0, 0, 0), []);
        }

        var termId = await db.AcademicTerms.Where(item => item.IsCurrent && item.InstitutionId == institutionId).Select(item => item.Id).SingleAsync(cancellationToken);
        var students = await db.Students.AsNoTracking()
            .Where(item => item.Program!.InstitutionId == institutionId && item.Status == "Active")
            .Include(item => item.Program)
            .OrderBy(item => item.LastName)
            .ThenBy(item => item.FirstName)
            .ToListAsync(cancellationToken);
        var enrollments = await db.Enrollments.AsNoTracking().Where(item => item.AcademicTermId == termId && item.Status == "Confirmed").ToDictionaryAsync(item => item.StudentId, cancellationToken);
        var assessments = await db.Assessments.AsNoTracking().Where(item => item.AcademicTermId == termId).ToDictionaryAsync(item => item.StudentId, cancellationToken);
        var ledgerTotals = await db.LedgerEntries.AsNoTracking().Where(item => item.AcademicTermId == termId).GroupBy(item => item.StudentId).Select(group => new { StudentId = group.Key, Paid = -group.Sum(item => item.Amount) }).ToDictionaryAsync(item => item.StudentId, cancellationToken);
        var accounts = students.Select(student =>
        {
            var paid = ledgerTotals.TryGetValue(student.Id, out var ledger) ? ledger.Paid : 0;
            return ToAccount(student, enrollments.GetValueOrDefault(student.Id), assessments.GetValueOrDefault(student.Id), paid);
        }).ToArray();
        var totals = new FinanceTotalsResponse(accounts.Sum(item => item.Assessed), accounts.Sum(item => item.Paid), accounts.Sum(item => item.Outstanding));
        return new(term, totals, accounts);
    }

    public async Task<FinanceAccountDetailResponse> GetAccountAsync(ClaimsPrincipal user, Guid studentPublicId, Guid termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var student = await db.Students.AsNoTracking().Include(item => item.Program).SingleOrDefaultAsync(item => item.PublicId == studentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var term = await db.AcademicTerms.AsNoTracking().SingleOrDefaultAsync(item => item.PublicId == termPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The academic term was not found in the authorized scope.");
        var enrollment = await db.Enrollments.AsNoTracking().SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id && item.Status == "Confirmed", cancellationToken);
        var assessment = await db.Assessments.AsNoTracking().SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id, cancellationToken);
        var entries = await ReadLedgerAsync(student.Id, term.Id, cancellationToken);
        var transactions = await db.PaymentTransactions.AsNoTracking()
            .Where(item => item.StudentId == student.Id && item.AcademicTermId == term.Id)
            .OrderByDescending(item => item.CreatedAtUtc)
            .Select(item => new FinancePaymentTransactionResponse(item.PublicId, item.Provider, item.ExternalPaymentId, item.Amount, item.Currency, item.Status, item.FailureReason, item.CreatedAtUtc, item.CompletedAtUtc))
            .ToListAsync(cancellationToken);
        return new(ToAssessment(assessment, student.FirstName + " " + student.LastName, student.StudentNumber, term.Label, enrollment?.TotalUnits ?? 0, entries), entries, transactions,
            assessment == null ? [] : await installments.GetAsync(assessment.Id, -entries.Sum(entry => entry.Amount), cancellationToken));
    }

    public async Task<FinanceAccountDetailResponse> GenerateAssessmentAsync(ClaimsPrincipal user, GenerateAssessmentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var student = await db.Students.Include(item => item.Program).SingleOrDefaultAsync(item => item.PublicId == request.StudentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.PublicId == request.AcademicTermPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The academic term was not found in the authorized scope.");
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id && item.Status == "Confirmed", cancellationToken)
            ?? throw new InvalidOperationException("A confirmed enrollment is required before assessment generation.");
        var existing = await db.Assessments.SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id, cancellationToken);
        if (existing is not null)
        {
            return await GetAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
        }

        var schedule = await tuitionSchedules.FindAsync(term.Id, student.ProgramId, cancellationToken)
            ?? throw new InvalidOperationException("Configure an approved tuition schedule for this term first.");
        var total = schedule.Calculate(enrollment.TotalUnits);
        db.Assessments.Add(new Assessment
        {
            StudentId = student.Id,
            AcademicTermId = term.Id,
            TotalAmount = total,
            Status = total == 0 ? "Paid" : "Open",
            AssessedUnits = enrollment.TotalUnits,
            TuitionPerUnit = schedule.TuitionPerUnit,
            FixedTuition = schedule.FixedTuition,
            MiscellaneousFee = schedule.MiscellaneousFee,
        });
        await db.SaveChangesAsync(cancellationToken);
        return await GetAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
    }

    public async Task<FinanceAccountDetailResponse> PostPaymentAsync(ClaimsPrincipal user, PostPaymentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var student = await db.Students.Include(item => item.Program).SingleOrDefaultAsync(item => item.PublicId == request.StudentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.PublicId == request.AcademicTermPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The academic term was not found in the authorized scope.");
        var method = request.PaymentMethodPublicId is Guid methodId
            ? await paymentMethods.FindAsync(institutionId, methodId, cancellationToken)
            : null;
        var existing = await db.LedgerEntries.SingleOrDefaultAsync(item => item.IdempotencyKey == request.IdempotencyKey.Trim(), cancellationToken);
        if (existing is not null)
        {
            if (existing.StudentId != student.Id || existing.AcademicTermId != term.Id || existing.EntryType != "Payment"
                || existing.Amount != -request.Amount || existing.Reference != request.Reference.Trim()
                || existing.PaymentMethodId != method?.Id)
                throw new InvalidOperationException("The request conflicts with an existing payment.");

            return await GetAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
        }
        if (method?.IsActive == false) throw new InvalidOperationException("Choose an active payment method.");

        var assessment = await db.Assessments.SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id, cancellationToken)
            ?? throw new InvalidOperationException("Generate an assessment before posting a payment.");
        var paid = -await db.LedgerEntries.Where(item => item.StudentId == student.Id && item.AcademicTermId == term.Id).SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0;
        var outstanding = assessment.TotalAmount - paid;
        if (request.Amount > outstanding)
        {
            throw new InvalidOperationException($"Payment exceeds the outstanding balance of {outstanding:N2}.");
        }
        var pendingCheckout = await db.PaymentTransactions.Where(item => item.StudentId == student.Id && item.AcademicTermId == term.Id
            && item.HostedCheckoutLiveMode != null && (item.Status == "Creating" || item.Status == "Pending"))
            .SumAsync(item => item.Amount, cancellationToken);
        if (request.Amount > outstanding - pendingCheckout)
            throw new InvalidOperationException("Close the open hosted checkout before posting this amount manually.");

        db.LedgerEntries.Add(new LedgerEntry
        {
            StudentId = student.Id,
            AcademicTermId = term.Id,
            Amount = -request.Amount,
            EntryType = "Payment",
            Description = "Payment received",
            Reference = request.Reference.Trim(),
            IdempotencyKey = request.IdempotencyKey.Trim(),
            PaymentMethodId = method?.Id,
            PaymentMethodName = method?.Name,
        });
        assessment.Status = outstanding - request.Amount <= 0 ? "Paid" : "Partially paid";
        await notifications.QueueForStudentAsync(student.Id, $"payment:{request.IdempotencyKey.Trim()}", "Payment recorded",
            "A payment has been posted to your student account.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
    }

    public async Task<FinanceAccountDetailResponse> CorrectPaymentAsync(ClaimsPrincipal user, Guid paymentPublicId, PaymentCorrectionRequest request, bool isRefund, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var payment = await db.LedgerEntries.Include(item => item.Student).Include(item => item.AcademicTerm)
            .SingleOrDefaultAsync(item => item.PublicId == paymentPublicId && item.EntryType == "Payment"
                && item.Student!.Program!.InstitutionId == institutionId && item.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The payment was not found.");
        if (await db.PaymentTransactions.AnyAsync(item => item.IdempotencyKey == payment.IdempotencyKey
            && item.StudentId == payment.StudentId && item.AcademicTermId == payment.AcademicTermId
            && item.HostedCheckoutLiveMode != null, cancellationToken))
            throw new InvalidOperationException("This payment requires a provider refund and settlement review.");
        var entryType = isRefund ? "Refund" : "Reversal";
        var amount = isRefund ? request.Amount ?? throw new InvalidOperationException("Enter a refund amount.") : -payment.Amount;
        if (!isRefund && request.Amount is not null) throw new InvalidOperationException("A reversal must reverse the full payment.");
        var reason = request.Reason.Trim();
        var idempotencyKey = request.IdempotencyKey.Trim();
        var existing = await db.LedgerEntries.SingleOrDefaultAsync(item => item.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (existing.CorrectsPaymentId != payment.Id || existing.EntryType != entryType || existing.Amount != amount || existing.Description != reason)
                throw new InvalidOperationException("The request conflicts with an existing ledger entry.");

            return await GetAccountAsync(user, payment.Student!.PublicId, payment.AcademicTerm!.PublicId, cancellationToken);
        }
        var alreadyReturned = await db.LedgerEntries.Where(item => item.CorrectsPaymentId == payment.Id)
            .SumAsync(item => item.Amount, cancellationToken);
        if (amount + alreadyReturned > -payment.Amount)
            throw new InvalidOperationException("The correction exceeds the remaining refundable amount.");

        var assessment = await db.Assessments.SingleAsync(item => item.StudentId == payment.StudentId && item.AcademicTermId == payment.AcademicTermId, cancellationToken);
        var netLedger = await db.LedgerEntries.Where(item => item.StudentId == payment.StudentId && item.AcademicTermId == payment.AcademicTermId)
            .SumAsync(item => item.Amount, cancellationToken);
        db.LedgerEntries.Add(new LedgerEntry
        {
            StudentId = payment.StudentId,
            AcademicTermId = payment.AcademicTermId,
            Amount = amount,
            EntryType = entryType,
            Description = reason,
            Reference = payment.Reference,
            IdempotencyKey = idempotencyKey,
            CorrectsPaymentId = payment.Id,
            PaymentMethodId = payment.PaymentMethodId,
            PaymentMethodName = payment.PaymentMethodName,
        });
        var outstanding = assessment.TotalAmount + netLedger + amount;
        assessment.Status = outstanding <= 0 ? "Paid" : outstanding >= assessment.TotalAmount ? "Open" : "Partially paid";
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAccountAsync(user, payment.Student!.PublicId, payment.AcademicTerm!.PublicId, cancellationToken);
    }

    public async Task<FinanceAccountDetailResponse> CreatePaymentIntentAsync(ClaimsPrincipal user, CreatePaymentIntentRequest request, CancellationToken cancellationToken)
    {
        if (string.Equals(request.Provider.Trim(), PayMongoClient.Provider, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use hosted checkout to start a PayMongo payment.");
        var institutionId = RequireInstitutionId(user);
        var student = await db.Students.Include(item => item.Program)
            .SingleOrDefaultAsync(item => item.PublicId == request.StudentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.PublicId == request.AcademicTermPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The academic term was not found in the authorized scope.");
        var existing = await db.PaymentTransactions.SingleOrDefaultAsync(item => item.IdempotencyKey == request.IdempotencyKey.Trim(), cancellationToken);
        if (existing is not null)
        {
            if (existing.StudentId != student.Id || existing.AcademicTermId != term.Id || existing.Amount != request.Amount)
            {
                throw new InvalidOperationException("The payment idempotency key is already associated with another payment.");
            }

            return await GetAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
        }

        var assessment = await db.Assessments.SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id, cancellationToken)
            ?? throw new InvalidOperationException("Generate an assessment before creating a payment intent.");
        var paid = -await db.LedgerEntries.Where(item => item.StudentId == student.Id && item.AcademicTermId == term.Id).SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0;
        if (request.Amount > assessment.TotalAmount - paid)
        {
            throw new InvalidOperationException("Payment intent amount exceeds the outstanding balance.");
        }

        db.PaymentTransactions.Add(new PaymentTransaction
        {
            StudentId = student.Id,
            AcademicTermId = term.Id,
            Provider = request.Provider.Trim(),
            ExternalPaymentId = request.ExternalPaymentId.Trim(),
            IdempotencyKey = request.IdempotencyKey.Trim(),
            Amount = decimal.Round(request.Amount, 2),
        });
        await db.SaveChangesAsync(cancellationToken);
        return await GetAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
    }

    public async Task<FinanceAccountDetailResponse> ReconcilePaymentWebhookAsync(string provider, PaymentWebhookRequest request, string webhookKey, CancellationToken cancellationToken)
    {
        var expectedKey = configuration["TERSIVANTA_PAYMENT_WEBHOOK_KEY"];
        if (string.IsNullOrWhiteSpace(expectedKey) && environment.IsDevelopment())
        {
            expectedKey = "tersivanta-development-payment-webhook-key";
        }

        if (string.IsNullOrWhiteSpace(expectedKey) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expectedKey), Encoding.UTF8.GetBytes(webhookKey)))
        {
            throw new UnauthorizedAccessException("The payment webhook signature is invalid.");
        }

        await using var databaseTransaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var transaction = await db.PaymentTransactions
            .Include(item => item.Student).ThenInclude(item => item!.Program)
            .SingleOrDefaultAsync(item => item.Provider == provider.Trim() && item.ExternalPaymentId == request.ExternalPaymentId.Trim()
                && item.HostedCheckoutLiveMode == null, cancellationToken)
            ?? throw new KeyNotFoundException("The payment transaction was not found.");
        if (transaction.Amount != request.Amount)
        {
            throw new InvalidOperationException("The webhook amount does not match the payment intent.");
        }

        if (transaction.Status == "Completed")
        {
            return await GetAccountByIdsAsync(transaction.Student!.Program!.InstitutionId, transaction.Student.PublicId, transaction.AcademicTermId, cancellationToken);
        }

        if (request.Status.Equals("Failed", StringComparison.OrdinalIgnoreCase))
        {
            transaction.Status = "Failed";
            transaction.FailureReason = request.FailureReason?.Trim();
            await db.SaveChangesAsync(cancellationToken);
            await databaseTransaction.CommitAsync(cancellationToken);
            return await GetAccountByIdsAsync(transaction.Student!.Program!.InstitutionId, transaction.Student.PublicId, transaction.AcademicTermId, cancellationToken);
        }

        var assessment = await db.Assessments.SingleOrDefaultAsync(item => item.StudentId == transaction.StudentId && item.AcademicTermId == transaction.AcademicTermId, cancellationToken)
            ?? throw new InvalidOperationException("Generate an assessment before completing a payment intent.");
        var paid = -await db.LedgerEntries.Where(item => item.StudentId == transaction.StudentId && item.AcademicTermId == transaction.AcademicTermId).SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0;
        if (transaction.Amount > assessment.TotalAmount - paid)
        {
            throw new InvalidOperationException("The payment transaction exceeds the outstanding balance.");
        }

        db.LedgerEntries.Add(new LedgerEntry
        {
            StudentId = transaction.StudentId,
            AcademicTermId = transaction.AcademicTermId,
            Amount = -transaction.Amount,
            EntryType = "Payment",
            Description = $"{transaction.Provider} payment received",
            Reference = transaction.ExternalPaymentId,
            IdempotencyKey = transaction.IdempotencyKey,
        });
        transaction.Status = "Completed";
        await notifications.QueueForStudentAsync(transaction.StudentId, $"payment:{transaction.PublicId}", "Payment recorded",
            "A payment has been posted to your student account.", cancellationToken);
        transaction.CompletedAtUtc = DateTime.UtcNow;
        assessment.Status = assessment.TotalAmount - paid - transaction.Amount <= 0 ? "Paid" : "Partially paid";
        await db.SaveChangesAsync(cancellationToken);
        await databaseTransaction.CommitAsync(cancellationToken);
        return await GetAccountByIdsAsync(transaction.Student!.Program!.InstitutionId, transaction.Student.PublicId, transaction.AcademicTermId, cancellationToken);
    }

    private async Task<FinanceAccountDetailResponse> GetAccountByIdsAsync(long institutionId, Guid studentPublicId, long termId, CancellationToken cancellationToken)
    {
        var termPublicId = await db.AcademicTerms.Where(item => item.Id == termId && item.InstitutionId == institutionId).Select(item => item.PublicId).SingleAsync(cancellationToken);
        return await GetAccountByIdsAsync(institutionId, studentPublicId, termPublicId, cancellationToken);
    }

    private async Task<FinanceAccountDetailResponse> GetAccountByIdsAsync(long institutionId, Guid studentPublicId, Guid termPublicId, CancellationToken cancellationToken)
    {
        var student = await db.Students.AsNoTracking().Include(item => item.Program).SingleAsync(item => item.PublicId == studentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken);
        var term = await db.AcademicTerms.AsNoTracking().SingleAsync(item => item.PublicId == termPublicId && item.InstitutionId == institutionId, cancellationToken);
        var enrollment = await db.Enrollments.AsNoTracking().SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id && item.Status == "Confirmed", cancellationToken);
        var assessment = await db.Assessments.AsNoTracking().SingleOrDefaultAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id, cancellationToken);
        var entries = await ReadLedgerAsync(student.Id, term.Id, cancellationToken);
        var transactions = await db.PaymentTransactions.AsNoTracking().Where(item => item.StudentId == student.Id && item.AcademicTermId == term.Id).OrderByDescending(item => item.CreatedAtUtc).Select(item => new FinancePaymentTransactionResponse(item.PublicId, item.Provider, item.ExternalPaymentId, item.Amount, item.Currency, item.Status, item.FailureReason, item.CreatedAtUtc, item.CompletedAtUtc)).ToListAsync(cancellationToken);
        return new(ToAssessment(assessment, student.FirstName + " " + student.LastName, student.StudentNumber, term.Label, enrollment?.TotalUnits ?? 0, entries), entries, transactions,
            assessment == null ? [] : await installments.GetAsync(assessment.Id, -entries.Sum(entry => entry.Amount), cancellationToken));
    }

    private Task<List<FinanceLedgerEntryResponse>> ReadLedgerAsync(long studentId, long termId, CancellationToken cancellationToken) =>
        db.LedgerEntries.AsNoTracking().Where(item => item.StudentId == studentId && item.AcademicTermId == termId)
            .OrderByDescending(item => item.PostedAtUtc)
            .Select(item => new FinanceLedgerEntryResponse(item.PublicId, item.PostedAtUtc, item.EntryType, item.Description, item.Reference,
                item.Amount, item.PaymentMethodName, db.PaymentTransactions.Any(payment => payment.StudentId == item.StudentId
                    && payment.AcademicTermId == item.AcademicTermId && payment.IdempotencyKey == item.IdempotencyKey && payment.HostedCheckoutLiveMode != null)))
            .ToListAsync(cancellationToken);

    private static FinanceAccountResponse ToAccount(Features.Students.Entities.Student student, Features.Enrollments.Entities.Enrollment? enrollment, Assessment? assessment, decimal paid)
    {
        var assessed = assessment?.TotalAmount ?? 0;
        return new(student.PublicId, student.StudentNumber, student.FirstName + " " + student.LastName, student.Program!.Code, enrollment?.TotalUnits ?? 0, assessed, paid, Math.Max(0, assessed - paid), assessment?.Status ?? "Not assessed");
    }

    private static FinanceAssessmentResponse? ToAssessment(Assessment? assessment, string studentName, string studentNumber, string term, decimal totalUnits, IReadOnlyList<FinanceLedgerEntryResponse> entries)
    {
        if (assessment is null)
        {
            return null;
        }

        var paid = -entries.Sum(entry => entry.Amount);
        return new(assessment.PublicId, studentName, studentNumber, term, totalUnits, assessment.TotalAmount, paid, Math.Max(0, assessment.TotalAmount - paid), assessment.Status);
    }

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}
