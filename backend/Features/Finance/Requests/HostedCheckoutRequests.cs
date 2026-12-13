using FluentValidation;

namespace Tersivanta.Api.Features.Finance.Requests;

public sealed record BeginCheckoutRequest(Guid StudentPublicId, Guid AcademicTermPublicId, Guid RequestId, decimal Amount);

public sealed class BeginCheckoutValidator : AbstractValidator<BeginCheckoutRequest>
{
    public BeginCheckoutValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
        RuleFor(request => request.RequestId).NotEmpty();
        RuleFor(request => request.Amount).GreaterThanOrEqualTo(1).PrecisionScale(14, 2, true);
    }
}

public sealed record RecoverCheckoutRequest(string SessionId);

public sealed class RecoverCheckoutValidator : AbstractValidator<RecoverCheckoutRequest>
{
    public RecoverCheckoutValidator()
    {
        RuleFor(request => request.SessionId).NotEmpty().Matches("^cs_[A-Za-z0-9_]{1,117}$");
    }
}

public sealed record CheckoutAccountRequest(Guid StudentPublicId, Guid AcademicTermPublicId);

public sealed class CheckoutAccountValidator : AbstractValidator<CheckoutAccountRequest>
{
    public CheckoutAccountValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
    }
}
