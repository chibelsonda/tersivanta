using FluentValidation;
using Tersivanta.Api.Features.Admissions.Entities;

namespace Tersivanta.Api.Features.Admissions.Requests;

public sealed record SaveAdmissionRequirementRequest(Guid? PublicId, string Code, string Name, bool IsRequired, bool IsActive, string? ApplicantType);

public sealed class SaveAdmissionRequirementRequestValidator : AbstractValidator<SaveAdmissionRequirementRequest>
{
    public SaveAdmissionRequirementRequestValidator()
    {
        RuleFor(request => request.Code).NotEmpty().MaximumLength(32).Matches("^[A-Za-z0-9][A-Za-z0-9_-]*$");
        RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
        RuleFor(request => request.ApplicantType).Must(type => type is null || AdmissionApplication.ApplicantTypes.Contains(type))
            .WithMessage("Select a supported applicant type.");
    }
}

public sealed record SetAdmissionQuotaRequest(Guid TermPublicId, Guid CampusPublicId, Guid ProgramPublicId, int? SeatLimit);

public sealed class SetAdmissionQuotaRequestValidator : AbstractValidator<SetAdmissionQuotaRequest>
{
    public SetAdmissionQuotaRequestValidator()
    {
        RuleFor(request => request.TermPublicId).NotEmpty();
        RuleFor(request => request.CampusPublicId).NotEmpty();
        RuleFor(request => request.ProgramPublicId).NotEmpty();
        RuleFor(request => request.SeatLimit).InclusiveBetween(0, 100000);
    }
}

public sealed record VerifyAdmissionRequirementRequest(string? Note);

public sealed class VerifyAdmissionRequirementRequestValidator : AbstractValidator<VerifyAdmissionRequirementRequest>
{
    public VerifyAdmissionRequirementRequestValidator() => RuleFor(request => request.Note).MaximumLength(500);
}
