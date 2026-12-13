using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Responses;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class HostedCheckoutService(AppDbContext db, PayMongoConfiguration configuration, PayMongoClient provider, NotificationService notifications)
{
    public async Task<CheckoutAvailabilityResponse> GetAvailabilityAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitution(user);
        var publicId = await db.Institutions.Where(item => item.Id == institutionId).Select(item => item.PublicId).SingleAsync(cancellationToken);
        var credentials = configuration.ForInstitution(publicId);
        return new(credentials is not null && configuration.ReturnPage(user.IsInRole("student")) is not null, credentials?.LiveMode == true);
    }

    public async Task<CheckoutAccountResponse> GetAccountAsync(ClaimsPrincipal user, CheckoutAccountRequest request, CancellationToken cancellationToken)
    {
        var account = await ResolveAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
        var checkout = await AccountCheckouts(account).OrderByDescending(item => item.Id).FirstOrDefaultAsync(cancellationToken);
        var balance = await GetBalanceAsync(account.StudentId, account.TermId, cancellationToken);
        return new(balance ?? 0m, checkout is null ? null : ToResponse(checkout));
    }

    public async Task<HostedCheckoutResponse> BeginAsync(ClaimsPrincipal user, BeginCheckoutRequest request, CancellationToken cancellationToken)
    {
        var account = await ResolveAccountAsync(user, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken);
        var credentials = RequireCredentials(account.InstitutionPublicId);
        var checkout = await ReserveAsync(user, account, credentials, request, cancellationToken);
        if (checkout.Status != "Creating") return ToResponse(checkout);
        if (DateTime.UtcNow - checkout.CreatedAtUtc >= TimeSpan.FromHours(23) || checkout.HostedCheckoutKeyFingerprint != credentials.KeyFingerprint)
            throw new InvalidOperationException("Ask accounting to recover the original session from PayMongo before opening a replacement.");
        PayMongoSession session;
        try
        {
            session = await provider.CreateAsync(credentials, checkout.PublicId, checkout.Amount, checkout.HostedCheckoutReturnUrl!,
                checkout.HostedCheckoutMethods!, cancellationToken);
        }
        catch (PayMongoCheckoutRejectedException exception)
        {
            await AccountCheckouts(account).Where(item => item.PublicId == checkout.PublicId && item.Status == "Creating")
                .ExecuteUpdateAsync(changes => changes.SetProperty(item => item.Status, "Failed")
                    .SetProperty(item => item.FailureReason, exception.Message), cancellationToken);
            throw;
        }
        if (session.CheckoutUrl is null && session.Payment is null && !session.Expired)
            throw new InvalidOperationException("PayMongo returned a checkout without a hosted link. Retry the same checkout.");
        return await ApplySessionAsync(account.InstitutionId, credentials.LiveMode, checkout.PublicId, session, cancellationToken)
            ?? throw new KeyNotFoundException("The checkout was not found.");
    }

    public async Task<HostedCheckoutResponse> CheckAsync(ClaimsPrincipal user, Guid publicId, bool expire, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitution(user);
        var checkout = await FindAuthorizedCheckoutAsync(user, institutionId, publicId, cancellationToken);
        if (checkout.Status == "Creating")
            throw new InvalidOperationException("Finish opening this checkout before checking or expiring it.");

        if (checkout.Status is "Completed" or "Expired" or "Failed") return ToResponse(checkout);
        var credentials = RequireCredentials(checkout.AcademicTerm!.Institution!.PublicId);
        if (checkout.HostedCheckoutLiveMode != credentials.LiveMode) throw new InvalidOperationException("The original PayMongo mode is required to manage this checkout.");
        var session = expire
            ? await provider.ExpireAsync(credentials, checkout.ExternalPaymentId, cancellationToken)
            : await provider.RetrieveAsync(credentials, checkout.ExternalPaymentId, cancellationToken);
        var result = await ApplySessionAsync(institutionId, credentials.LiveMode, publicId, session, cancellationToken)
            ?? throw new KeyNotFoundException("The checkout was not found.");
        if (expire && result.Status == "Pending")
            throw new InvalidOperationException("PayMongo kept this checkout open. Check again when the payment attempt finishes.");
        return result;
    }

    public async Task<HostedCheckoutResponse> RecoverAsync(ClaimsPrincipal user, Guid publicId, string sessionId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitution(user);
        var checkout = await FindAuthorizedCheckoutAsync(user, institutionId, publicId, cancellationToken);
        if (checkout.Status != "Creating" && checkout.ExternalPaymentId != sessionId)
            throw new InvalidOperationException("This checkout already has a confirmed session.");
        var credentials = RequireCredentials(checkout.AcademicTerm!.Institution!.PublicId);
        if (checkout.HostedCheckoutLiveMode != credentials.LiveMode)
            throw new InvalidOperationException("The original PayMongo mode is required to recover this checkout.");
        var session = await provider.RetrieveAsync(credentials, sessionId, cancellationToken);
        if (session.SessionId != sessionId) throw new InvalidOperationException("PayMongo returned a different session.");
        return await ApplySessionAsync(institutionId, credentials.LiveMode, publicId, session, cancellationToken)
            ?? throw new KeyNotFoundException("The checkout was not found.");
    }

    public async Task ReceiveWebhookAsync(Guid institutionPublicId, string signature, byte[] body, CancellationToken cancellationToken)
    {
        var credentials = configuration.ForInstitution(institutionPublicId)
            ?? throw new UnauthorizedAccessException("The PayMongo webhook is unavailable.");
        var session = PayMongoClient.VerifyWebhook(credentials, signature, body);
        if (session is null) return;
        var institutionId = await db.Institutions.Where(item => item.PublicId == institutionPublicId)
            .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("The institution was not found.");
        await ApplySessionAsync(institutionId, credentials.LiveMode, session.Reference, session, cancellationToken);
    }

    private async Task<PaymentTransaction> ReserveAsync(ClaimsPrincipal user, CheckoutAccount account, PayMongoCredentials credentials,
        BeginCheckoutRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var accountCheckouts = AccountCheckouts(account);
        var existing = await accountCheckouts.AsNoTracking().SingleOrDefaultAsync(item => item.PublicId == request.RequestId, cancellationToken);
        if (existing is not null)
        {
            if (existing.Amount != request.Amount || existing.HostedCheckoutLiveMode != credentials.LiveMode)
                throw new InvalidOperationException("The request conflicts with an existing checkout.");
            return existing;
        }
        if (await accountCheckouts.AnyAsync(item => item.Status == "Creating" || item.Status == "Pending", cancellationToken))
            throw new InvalidOperationException("This account already has an open checkout. Resume or close it before opening another.");
        var balance = await GetBalanceAsync(account.StudentId, account.TermId, cancellationToken)
            ?? throw new InvalidOperationException("Generate an assessment before opening checkout.");
        if (request.Amount > balance) throw new InvalidOperationException("The checkout amount exceeds the remaining balance.");
        var returnPage = configuration.ReturnPage(user.IsInRole("student"))
            ?? throw new InvalidOperationException("The payment return page has not been configured.");

        var checkout = new PaymentTransaction
        {
            PublicId = request.RequestId,
            StudentId = account.StudentId,
            AcademicTermId = account.TermId,
            Provider = PayMongoClient.Provider,
            ExternalPaymentId = request.RequestId.ToString("N"),
            IdempotencyKey = $"paymongo-hosted:{Guid.NewGuid():N}",
            Status = "Creating",
            Amount = request.Amount,
            HostedCheckoutLiveMode = credentials.LiveMode,
            HostedCheckoutReturnUrl = returnPage.AbsoluteUri,
            HostedCheckoutMethods = credentials.Methods,
            HostedCheckoutKeyFingerprint = credentials.KeyFingerprint,
        };
        db.PaymentTransactions.Add(checkout);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.Entry(checkout).State = EntityState.Detached;
        return checkout;
    }

    private async Task<HostedCheckoutResponse?> ApplySessionAsync(long institutionId, bool liveMode, Guid publicId,
        PayMongoSession session, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var checkout = await HostedCheckouts(institutionId).SingleOrDefaultAsync(item => item.PublicId == publicId, cancellationToken);
        if (checkout is null) return null;
        if (session.Reference != publicId || checkout.HostedCheckoutLiveMode != liveMode
            || (checkout.ExternalPaymentId != checkout.PublicId.ToString("N") && checkout.ExternalPaymentId != session.SessionId))
            throw new InvalidOperationException("The PayMongo session does not match this checkout.");
        if (session.Payment is { } payment && (payment.Amount != checkout.Amount
            || (checkout.ProviderPaymentId is not null && checkout.ProviderPaymentId != payment.PaymentId)))
            throw new InvalidOperationException("The confirmed PayMongo payment does not match this checkout.");
        if (checkout.Status == "Completed") return ToResponse(checkout);
        if (checkout.Status == "Expired" && session.Payment is null) return ToResponse(checkout);
        if (checkout.Status == "Failed" && session.Payment is null) return ToResponse(checkout);

        checkout.ExternalPaymentId = session.SessionId;
        checkout.FailureReason = null;
        checkout.HostedCheckoutUrl = session.CheckoutUrl ?? checkout.HostedCheckoutUrl;
        if (session.Payment is { } paid)
        {
            await PostVerifiedPaymentAsync(checkout, paid, cancellationToken);
            checkout.HostedCheckoutUrl = null;
        }
        else
        {
            checkout.Status = session.Expired ? "Expired" : "Pending";
            if (session.Expired) checkout.HostedCheckoutUrl = null;
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(checkout);
    }

    private async Task PostVerifiedPaymentAsync(PaymentTransaction checkout, PayMongoPayment payment, CancellationToken cancellationToken)
    {
        var assessment = await db.Assessments.SingleOrDefaultAsync(item => item.StudentId == checkout.StudentId
            && item.AcademicTermId == checkout.AcademicTermId, cancellationToken)
            ?? throw new InvalidOperationException("The confirmed payment needs an accounting review because its assessment is missing.");
        var netLedger = await db.LedgerEntries.Where(item => item.StudentId == checkout.StudentId && item.AcademicTermId == checkout.AcademicTermId)
            .SumAsync(item => item.Amount, cancellationToken);
        db.LedgerEntries.Add(new LedgerEntry
        {
            StudentId = checkout.StudentId,
            AcademicTermId = checkout.AcademicTermId,
            Amount = -payment.Amount,
            EntryType = "Payment",
            Description = "PayMongo hosted payment received",
            Reference = payment.PaymentId,
            IdempotencyKey = checkout.IdempotencyKey,
            PaymentMethodName = "PayMongo",
        });
        var balance = assessment.TotalAmount + netLedger - payment.Amount;
        assessment.Status = balance <= 0 ? "Paid" : "Partially paid";
        checkout.Status = "Completed";
        checkout.CompletedAtUtc = DateTime.UtcNow;
        checkout.ProviderPaymentId = payment.PaymentId;
        await notifications.QueueForStudentAsync(checkout.StudentId, $"payment:{checkout.PublicId}", "Payment recorded",
            "A verified payment has been posted to your student account.", cancellationToken);
    }

    private async Task<CheckoutAccount> ResolveAccountAsync(ClaimsPrincipal user, Guid studentPublicId, Guid termPublicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitution(user);
        var studentId = await AuthorizedStudents(user, institutionId).Where(item => item.PublicId == studentPublicId)
            .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found.");
        var term = await db.AcademicTerms.AsNoTracking().Where(item => item.PublicId == termPublicId && item.InstitutionId == institutionId)
            .Select(item => new { item.Id, InstitutionPublicId = item.Institution!.PublicId }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("The academic term was not found.");
        return new(studentId, term.Id, institutionId, term.InstitutionPublicId);
    }

    private IQueryable<Student> AuthorizedStudents(ClaimsPrincipal user, long institutionId)
    {
        var email = user.FindFirstValue(ClaimTypes.Email);
        var ownAccount = user.IsInRole("student");
        return db.Students.Where(item => item.Program!.InstitutionId == institutionId
            && (!ownAccount || (email != null && item.Email.ToLower() == email)));
    }

    private async Task<PaymentTransaction> FindAuthorizedCheckoutAsync(ClaimsPrincipal user, long institutionId, Guid publicId, CancellationToken cancellationToken)
    {
        var students = AuthorizedStudents(user, institutionId);
        return await HostedCheckouts(institutionId).AsNoTracking().Include(item => item.AcademicTerm).ThenInclude(term => term!.Institution)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && students.Any(student => student.Id == item.StudentId), cancellationToken)
            ?? throw new KeyNotFoundException("The checkout was not found.");
    }

    private IQueryable<PaymentTransaction> HostedCheckouts(long institutionId) =>
        db.PaymentTransactions.Where(item => item.Provider == PayMongoClient.Provider && item.HostedCheckoutLiveMode != null
            && item.AcademicTerm!.InstitutionId == institutionId && item.Student!.Program!.InstitutionId == institutionId);

    private IQueryable<PaymentTransaction> AccountCheckouts(CheckoutAccount account) =>
        HostedCheckouts(account.InstitutionId).Where(item => item.StudentId == account.StudentId && item.AcademicTermId == account.TermId);

    private async Task<decimal?> GetBalanceAsync(long studentId, long termId, CancellationToken cancellationToken)
    {
        return await db.Assessments.AsNoTracking().Where(item => item.StudentId == studentId && item.AcademicTermId == termId)
            .Select(item => (decimal?)(item.TotalAmount + db.LedgerEntries.Where(entry => entry.StudentId == studentId && entry.AcademicTermId == termId)
                .Sum(entry => entry.Amount))).SingleOrDefaultAsync(cancellationToken);
    }

    private PayMongoCredentials RequireCredentials(Guid institutionPublicId) => configuration.ForInstitution(institutionPublicId)
        ?? throw new InvalidOperationException("Hosted checkout is unavailable for this institution.");

    private static long RequireInstitution(ClaimsPrincipal user) =>
        long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
            ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");

    private static HostedCheckoutResponse ToResponse(PaymentTransaction checkout) =>
        new(checkout.PublicId, checkout.Amount, checkout.Currency, checkout.Status, checkout.HostedCheckoutLiveMode == true,
            checkout.Status == "Pending" ? checkout.HostedCheckoutUrl : null, checkout.CompletedAtUtc, checkout.FailureReason);

    private sealed record CheckoutAccount(long StudentId, long TermId, long InstitutionId, Guid InstitutionPublicId);
}
