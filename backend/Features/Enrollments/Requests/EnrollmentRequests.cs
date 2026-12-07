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
