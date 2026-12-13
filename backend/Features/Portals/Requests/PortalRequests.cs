using FluentValidation;
using Tersivanta.Api.Features.Admissions.Entities;

namespace Tersivanta.Api.Features.Portals.Requests;

public sealed record SubmitApplicationRequest(Guid ProgramPublicId, Guid CampusPublicId, string Type);

public sealed class SubmitApplicationRequestValidator : AbstractValidator<SubmitApplicationRequest>
{
    public SubmitApplicationRequestValidator()
    {
        RuleFor(request => request.ProgramPublicId).NotEmpty();
        RuleFor(request => request.CampusPublicId).NotEmpty();
        RuleFor(request => request.Type).Must(type => AdmissionApplication.ApplicantTypes.Contains(type)).WithMessage("Select a supported applicant type.");
    }
}
