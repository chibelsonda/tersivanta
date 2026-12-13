using FluentValidation;

namespace Tersivanta.Api.Features.Portals.Requests;

public sealed record SubmitApplicationRequest(Guid ProgramPublicId, Guid CampusPublicId, string Type);

public sealed class SubmitApplicationRequestValidator : AbstractValidator<SubmitApplicationRequest>
{
    private static readonly string[] Types = ["Freshman", "Transferee", "Returning", "Graduate"];

    public SubmitApplicationRequestValidator()
    {
        RuleFor(request => request.ProgramPublicId).NotEmpty();
        RuleFor(request => request.CampusPublicId).NotEmpty();
        RuleFor(request => request.Type).Must(type => Types.Contains(type)).WithMessage("Select a supported applicant type.");
    }
}
