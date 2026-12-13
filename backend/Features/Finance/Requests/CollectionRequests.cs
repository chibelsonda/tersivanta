using FluentValidation;

namespace Tersivanta.Api.Features.Finance.Requests;

public sealed record DailyCollectionsRequest(DateOnly? Date = null, int Page = 1, int PageSize = 25,
    Guid? CampusPublicId = null, Guid? DepartmentPublicId = null);

public sealed class DailyCollectionsValidator : AbstractValidator<DailyCollectionsRequest>
{
    public DailyCollectionsValidator()
    {
        RuleFor(request => request.Date).Must(date => date is null || (date > DateOnly.MinValue && date < DateOnly.MaxValue))
            .WithMessage("Select a date from 0001-01-02 through 9999-12-30.");
        RuleFor(request => request.Page).InclusiveBetween(1, int.MaxValue / 100);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
        RuleFor(request => request.CampusPublicId).NotEqual(Guid.Empty);
        RuleFor(request => request.DepartmentPublicId).NotEqual(Guid.Empty);
    }
}

public sealed record SaveCollectionReconciliationRequest(
    Guid PublicId, Guid? CampusPublicId, DateOnly Date, int? ExpectedRevision, string SnapshotToken,
    decimal? VerifiedNet, string SourceReference, string? Notes, Guid? DepartmentPublicId = null);

public sealed class SaveCollectionReconciliationValidator : AbstractValidator<SaveCollectionReconciliationRequest>
{
    public SaveCollectionReconciliationValidator()
    {
        RuleFor(request => request.PublicId).NotEmpty();
        RuleFor(request => request.CampusPublicId).NotEqual(Guid.Empty);
        RuleFor(request => request.DepartmentPublicId).NotEqual(Guid.Empty);
        RuleFor(request => request.Date).Must(date => date > DateOnly.MinValue && date < DateOnly.MaxValue)
            .WithMessage("Select a date from 0001-01-02 through 9999-12-30.");
        RuleFor(request => request.ExpectedRevision).NotNull().GreaterThanOrEqualTo(0);
        RuleFor(request => request.SnapshotToken).NotEmpty().Matches("^[A-F0-9]{64}$");
        RuleFor(request => request.VerifiedNet).NotNull().PrecisionScale(14, 2, true);
        RuleFor(request => request.SourceReference).NotEmpty().MaximumLength(120);
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}
