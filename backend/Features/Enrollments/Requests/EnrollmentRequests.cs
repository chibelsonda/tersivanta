using FluentValidation;

namespace Tersivanta.Api.Features.Enrollments.Requests;

public sealed record CreateEnrollmentRequest(Guid StudentPublicId, Guid AcademicTermPublicId);

public sealed class CreateEnrollmentRequestValidator : AbstractValidator<CreateEnrollmentRequest>
{
    public CreateEnrollmentRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
    }
}

public sealed record AddEnrollmentItemRequest(Guid OfferingPublicId);

public sealed class AddEnrollmentItemRequestValidator : AbstractValidator<AddEnrollmentItemRequest>
{
    public AddEnrollmentItemRequestValidator()
    {
        RuleFor(request => request.OfferingPublicId).NotEmpty();
    }
}

public sealed record AmendEnrollmentRequest(Guid[] OfferingPublicIds, string Reason);

public sealed class AmendEnrollmentRequestValidator : AbstractValidator<AmendEnrollmentRequest>
{
    public AmendEnrollmentRequestValidator()
    {
        RuleFor(request => request.OfferingPublicIds).NotEmpty().Must(items => items is { Length: <= 40 } && items.Distinct().Count() == items.Length)
            .WithMessage("Select up to 40 distinct offerings.");
        RuleForEach(request => request.OfferingPublicIds).NotEmpty();
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed record QuoteEnrollmentRequest(Guid[] OfferingPublicIds);

public sealed class QuoteEnrollmentRequestValidator : AbstractValidator<QuoteEnrollmentRequest>
{
    public QuoteEnrollmentRequestValidator()
    {
        RuleFor(request => request.OfferingPublicIds).NotNull().Must(items => items is { Length: <= 40 }
            && items.Distinct().Count() == items.Length);
        RuleForEach(request => request.OfferingPublicIds).NotEmpty();
    }
}
