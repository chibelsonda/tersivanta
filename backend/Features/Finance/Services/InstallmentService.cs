using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Responses;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class InstallmentService(AppDbContext db)
{
    public async Task<IReadOnlyList<AssessmentInstallmentResponse>> GetAsync(long assessmentId, decimal netPaid, CancellationToken cancellationToken)
    {
        var installments = await db.AssessmentInstallments.AsNoTracking().Where(item => item.AssessmentId == assessmentId)
            .OrderBy(item => item.Sequence).ToListAsync(cancellationToken);
        decimal applied = Math.Max(0, netPaid);
        return installments.Select(item =>
        {
            var paid = Math.Min(item.Amount, applied);
            applied -= paid;
            return new AssessmentInstallmentResponse(item.Sequence, item.DueOn, item.Amount, item.Amount - paid);
        }).ToArray();
    }

    public async Task<IReadOnlyList<AssessmentInstallmentResponse>> SetAsync(ClaimsPrincipal user, Guid assessmentPublicId, SetInstallmentsRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var assessment = await db.Assessments.SingleOrDefaultAsync(item => item.PublicId == assessmentPublicId
            && item.AcademicTerm!.InstitutionId == institutionId && item.Student!.Program!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The assessment was not found.");
        if (request.Installments.Count > 0 && request.Installments.Sum(item => item.Amount) != assessment.TotalAmount)
            throw new InvalidOperationException("Installment amounts must add up to the assessment total.");
        if (request.Installments.Select(item => item.DueOn).Distinct().Count() != request.Installments.Count)
            throw new InvalidOperationException("Each installment needs a different due date.");

        var existing = await db.AssessmentInstallments.Where(item => item.AssessmentId == assessment.Id).ToListAsync(cancellationToken);
        var requested = request.Installments.OrderBy(item => item.DueOn).ToArray();
        var indexed = existing.ToDictionary(item => item.Sequence);
        for (var index = 0; index < requested.Length; index++)
        {
            if (!indexed.Remove(index + 1, out var item))
            {
                item = new AssessmentInstallment { AssessmentId = assessment.Id, Sequence = index + 1 };
                db.AssessmentInstallments.Add(item);
            }
            item.DueOn = requested[index].DueOn;
            item.Amount = requested[index].Amount;
        }
        db.AssessmentInstallments.RemoveRange(indexed.Values);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var paid = -await db.LedgerEntries.Where(item => item.StudentId == assessment.StudentId && item.AcademicTermId == assessment.AcademicTermId)
            .SumAsync(item => item.Amount, cancellationToken);
        return await GetAsync(assessment.Id, paid, cancellationToken);
    }

    public async Task<PaymentReceiptResponse> ReceiptAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var email = user.FindFirstValue(ClaimTypes.Email);
        var restrictToStudent = user.IsInRole("student");
        return await db.LedgerEntries.AsNoTracking().Where(item => item.PublicId == publicId && item.EntryType == "Payment"
            && item.AcademicTerm!.InstitutionId == institutionId && item.Student!.Program!.InstitutionId == institutionId
            && (!restrictToStudent || (email != null && item.Student.Email.ToLower() == email)))
            .Select(item => new PaymentReceiptResponse(item.PublicId, item.AcademicTerm!.Institution!.Name,
                item.Student!.FirstName + " " + item.Student.LastName, item.Student.StudentNumber, item.AcademicTerm.Label,
                item.Reference, -item.Amount, item.PostedAtUtc, item.PaymentMethodName))
            .SingleOrDefaultAsync(cancellationToken) ?? throw new KeyNotFoundException("The payment receipt was not found.");
    }

    private static long GetInstitution(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
