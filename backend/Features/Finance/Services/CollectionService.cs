using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Responses;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class CollectionService(AppDbContext db)
{
    private static readonly TimeZoneInfo PostingTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Manila");
    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, PostingTimeZone));

    public async Task<DailyCollectionsResponse> GetDailyReportAsync(ClaimsPrincipal user, DailyCollectionsRequest request, CancellationToken cancellationToken)
    {
        var date = request.Date ?? Today;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var scope = await ResolveScopeAsync(user, request.CampusPublicId, request.DepartmentPublicId, cancellationToken);
        var entries = ScopedEntries(scope, date);
        var snapshot = await ReadSnapshotAsync(entries, scope, date, cancellationToken);
        var latest = await Reconciliations(scope, date).FirstOrDefaultAsync(cancellationToken);
        var rows = await entries.OrderByDescending(item => item.PostedAtUtc).ThenByDescending(item => item.Id)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(item => new DailyCollectionEntryResponse(item.PublicId, item.PostedAtUtc, item.Student!.StudentNumber,
                item.AcademicTerm!.Label, item.EntryType, item.Reference, -item.Amount, item.PaymentMethodName))
            .ToListAsync(cancellationToken);
        var departmentRestricted = ReadScopeClaim(user, InstitutionAccess.DepartmentClaim) is not null;
        var departmentCampus = departmentRestricted ? scope.DepartmentCampusId : null;
        var campuses = await db.Campuses.AsNoTracking()
            .Where(campus => campus.InstitutionId == scope.InstitutionId && (departmentCampus == null || campus.Id == departmentCampus))
            .OrderBy(campus => campus.Name).ThenBy(campus => campus.Id)
            .Select(campus => new CollectionScopeOptionResponse(campus.PublicId, campus.Name)).ToListAsync(cancellationToken);
        var departments = AuthorizedDepartments(user, scope.InstitutionId, scope.CampusId)
            .OrderBy(department => department.Name).ThenBy(department => department.Id)
            .Select(department => new CollectionScopeOptionResponse(department.PublicId, department.Name));
        var scopeOptions = new CollectionScopeResponse(scope.CampusPublicId, scope.DepartmentPublicId,
            ReadScopeClaim(user, InstitutionAccess.CampusClaim) is not null, departmentRestricted,
            campuses, await departments.ToListAsync(cancellationToken));
        await transaction.CommitAsync(cancellationToken);

        return new(date, snapshot.Count, snapshot.Payments, snapshot.Refunds, snapshot.Reversals, snapshot.Net, rows,
            snapshot.Token, scopeOptions,
            latest is null ? null : ToResponse(latest), latest is not null && latest.SnapshotToken != snapshot.Token, date <= Today);
    }

    public async Task<PagedResponse<CollectionReconciliationResponse>> GetHistoryAsync(
        ClaimsPrincipal user, DailyCollectionsRequest request, CancellationToken cancellationToken)
    {
        var date = request.Date ?? Today;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var scope = await ResolveScopeAsync(user, request.CampusPublicId, request.DepartmentPublicId, cancellationToken);
        var history = Reconciliations(scope, date);
        var total = await history.LongCountAsync(cancellationToken);
        var revisions = await history.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .ToListAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(revisions.Select(ToResponse).ToArray(), total);
    }

    public async Task<CollectionReconciliationResponse> SaveReconciliationAsync(
        ClaimsPrincipal user, SaveCollectionReconciliationRequest request, CancellationToken cancellationToken)
    {
        var actorPublicId = InstitutionAccess.RequireAccountPublicId(user);
        var sourceReference = request.SourceReference.Trim();
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        var verifiedNet = request.VerifiedNet!.Value;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var scope = await ResolveScopeAsync(user, request.CampusPublicId, request.DepartmentPublicId, cancellationToken);
        var actor = await db.Users.AsNoTracking().SingleAsync(item => item.InstitutionId == scope.InstitutionId
            && item.PublicId == actorPublicId && item.IsActive, cancellationToken);
        var history = Reconciliations(scope, request.Date);
        var existing = await history.SingleOrDefaultAsync(item => item.PublicId == request.PublicId, cancellationToken);
        if (existing is not null)
        {
            if (existing.RecordedByUserId != actor.Id || existing.SourceReference != sourceReference || existing.Notes != notes
                || existing.VerifiedNet != verifiedNet || existing.SnapshotToken != request.SnapshotToken
                || existing.Revision != request.ExpectedRevision + 1)
                throw new InvalidOperationException("This submission is already associated with a different reconciliation.");
            return ToResponse(existing);
        }

        if (request.Date > Today)
            throw new InvalidOperationException("Choose today or a past posting date to record a reconciliation.");
        var revision = await history.Select(item => (int?)item.Revision).FirstOrDefaultAsync(cancellationToken) ?? 0;
        var snapshot = await ReadSnapshotAsync(ScopedEntries(scope, request.Date), scope, request.Date, cancellationToken);
        if (request.ExpectedRevision != revision || request.SnapshotToken != snapshot.Token)
            throw new InvalidOperationException("The ledger or reconciliation changed. Reload the collections report and review the current totals.");
        if (verifiedNet != snapshot.Net && notes is null)
            throw new InvalidOperationException("Explain the difference between the verified amount and the ledger.");

        var reconciliation = new CollectionReconciliation
        {
            PublicId = request.PublicId,
            InstitutionId = scope.InstitutionId,
            CampusId = scope.CampusId,
            DepartmentId = scope.DepartmentId,
            Date = request.Date,
            Revision = revision + 1,
            RecordedByUserId = actor.Id,
            RecordedByName = actor.DisplayName,
            SnapshotToken = snapshot.Token,
            EntryCount = snapshot.Count,
            LedgerPayments = snapshot.Payments,
            LedgerRefunds = snapshot.Refunds,
            LedgerReversals = snapshot.Reversals,
            VerifiedNet = verifiedNet,
            SourceReference = sourceReference,
            Notes = notes,
        };
        db.CollectionReconciliations.Add(reconciliation);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(reconciliation);
    }

    private async Task<PostingScope> ResolveScopeAsync(
        ClaimsPrincipal user, Guid? campusPublicId, Guid? departmentPublicId, CancellationToken cancellationToken)
    {
        if (!long.TryParse(user.FindFirstValue("institution_id"), out var institutionId))
            throw new UnauthorizedAccessException("The session has no institution scope.");
        var assignedCampus = ReadScopeClaim(user, InstitutionAccess.CampusClaim);
        var campus = campusPublicId is null && assignedCampus is null ? null :
            await db.Campuses.AsNoTracking().Where(item => item.InstitutionId == institutionId
                && (assignedCampus == null || item.Id == assignedCampus) && (campusPublicId == null || item.PublicId == campusPublicId))
                .Select(item => new { item.Id, item.PublicId }).SingleOrDefaultAsync(cancellationToken)
                ?? throw new KeyNotFoundException("The campus was not found within your authorized scope.");
        var department = departmentPublicId is null && ReadScopeClaim(user, InstitutionAccess.DepartmentClaim) is null ? null :
            await AuthorizedDepartments(user, institutionId, campus?.Id)
                .Where(item => departmentPublicId == null || item.PublicId == departmentPublicId)
                .Select(item => new { item.Id, item.PublicId, CampusId = item.College == null ? null : item.College.CampusId })
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new KeyNotFoundException("The department was not found within your authorized scope.");
        return new(institutionId, campus?.Id, campus?.PublicId, department?.Id, department?.PublicId, department?.CampusId);
    }

    private IQueryable<Features.Institution.Entities.Department> AuthorizedDepartments(ClaimsPrincipal user, long institutionId, long? campusId)
    {
        var assignedDepartment = ReadScopeClaim(user, InstitutionAccess.DepartmentClaim);
        return db.Departments.IgnoreQueryFilters().AsNoTracking()
            .Where(item => item.InstitutionId == institutionId
                && (assignedDepartment == null || item.Id == assignedDepartment)
                && (campusId == null || item.CollegeId == null || item.College!.CampusId == null || item.College.CampusId == campusId));
    }

    private static long? ReadScopeClaim(ClaimsPrincipal user, string claim) =>
        long.TryParse(user.FindFirstValue(claim), out var scope) ? scope : null;

    private IOrderedQueryable<CollectionReconciliation> Reconciliations(PostingScope scope, DateOnly date) =>
        db.CollectionReconciliations.AsNoTracking().Where(item => item.InstitutionId == scope.InstitutionId
                && item.CampusId == scope.CampusId && item.DepartmentId == scope.DepartmentId && item.Date == date)
            .OrderByDescending(item => item.Revision);

    private IQueryable<LedgerEntry> ScopedEntries(PostingScope scope, DateOnly date)
    {
        var start = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), PostingTimeZone);
        var end = TimeZoneInfo.ConvertTimeToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue), PostingTimeZone);
        return db.LedgerEntries.AsNoTracking().Where(item => item.AcademicTerm!.InstitutionId == scope.InstitutionId
            && item.Student!.Program!.InstitutionId == scope.InstitutionId
            && (scope.CampusId == null || item.Student.CampusId == scope.CampusId)
            && (scope.DepartmentId == null || item.Student.Program.DepartmentId == scope.DepartmentId)
            && item.PostedAtUtc >= start && item.PostedAtUtc < end
            && (item.EntryType == "Payment" || item.EntryType == "Refund" || item.EntryType == "Reversal"));
    }

    private static async Task<CollectionSnapshot> ReadSnapshotAsync(
        IQueryable<LedgerEntry> entries, PostingScope scope, DateOnly date, CancellationToken cancellationToken)
    {
        var totals = await entries.GroupBy(item => item.EntryType)
            .Select(group => new { Type = group.Key, Count = group.LongCount(), Amount = group.Sum(item => item.Amount), LastEntry = group.Max(item => item.Id) })
            .ToDictionaryAsync(item => item.Type, cancellationToken);
        var payments = -(totals.GetValueOrDefault("Payment")?.Amount ?? 0m);
        var refunds = totals.GetValueOrDefault("Refund")?.Amount ?? 0m;
        var reversals = totals.GetValueOrDefault("Reversal")?.Amount ?? 0m;
        var ledgerVersion = string.Join('|', totals.Values.OrderBy(item => item.Type, StringComparer.Ordinal)
            .Select(item => FormattableString.Invariant($"{item.Type}:{item.Count}:{item.Amount:F2}:{item.LastEntry}")));
        var snapshot = FormattableString.Invariant($"{scope.InstitutionId}|{scope.CampusId}|{scope.DepartmentId}|{date:yyyy-MM-dd}|{ledgerVersion}");
        var token = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot)));
        return new(totals.Values.Sum(total => total.Count), payments, refunds, reversals, token);
    }

    private static CollectionReconciliationResponse ToResponse(CollectionReconciliation entry)
    {
        var ledgerNet = entry.LedgerPayments - entry.LedgerRefunds - entry.LedgerReversals;
        return new(entry.PublicId, entry.Revision, entry.RecordedByName, entry.CreatedAtUtc, entry.EntryCount, entry.LedgerPayments,
            entry.LedgerRefunds, entry.LedgerReversals, ledgerNet, entry.VerifiedNet, entry.VerifiedNet - ledgerNet, entry.SourceReference, entry.Notes);
    }

    private sealed record PostingScope(long InstitutionId, long? CampusId, Guid? CampusPublicId, long? DepartmentId,
        Guid? DepartmentPublicId, long? DepartmentCampusId);

    private sealed record CollectionSnapshot(long Count, decimal Payments, decimal Refunds, decimal Reversals, string Token)
    {
        public decimal Net => Payments - Refunds - Reversals;
    }
}
