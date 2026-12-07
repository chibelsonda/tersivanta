using FluentValidation;

namespace Tersivanta.Api.Features.Services.Requests;

public sealed record CreateServiceRequestRequest(
    Guid StudentPublicId,
    string ServiceType,
    string Description);

public sealed class CreateServiceRequestRequestValidator : AbstractValidator<CreateServiceRequestRequest>
{
    public CreateServiceRequestRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.ServiceType).NotEmpty().MaximumLength(80);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(500);
    }
}

public sealed record UpdateServiceRequestRequest(string Status, string? Notes);

public sealed class UpdateServiceRequestRequestValidator : AbstractValidator<UpdateServiceRequestRequest>
{
    private static readonly string[] Statuses = ["Requested", "In progress", "Completed", "Rejected"];

    public UpdateServiceRequestRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => Statuses.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Requested, In progress, Completed or Rejected.");
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}

public sealed record CreateClearanceRequest(
    Guid StudentPublicId,
    string Office,
    string? Notes);

public sealed class CreateClearanceRequestValidator : AbstractValidator<CreateClearanceRequest>
{
    public CreateClearanceRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.Office).NotEmpty().MaximumLength(80);
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}

public sealed record ClearClearanceRequest(string? Notes);

public sealed class ClearClearanceRequestValidator : AbstractValidator<ClearClearanceRequest>
{
    public ClearClearanceRequestValidator() => RuleFor(request => request.Notes).MaximumLength(500);
}
