using FluentValidation;
using Tersivanta.Api.Common.Security;

namespace Tersivanta.Api.Features.Administration.Requests;

public sealed record UpdateWorkflowPermissionRequest(string Operation, string Role, bool? Allowed);

public sealed class UpdateWorkflowPermissionValidator : AbstractValidator<UpdateWorkflowPermissionRequest>
{
    public UpdateWorkflowPermissionValidator()
    {
        RuleFor(request => request.Operation).NotEmpty();
        RuleFor(request => request.Role).Must((request, role) => WorkflowPermissions.IsManagedRole(request.Operation, role))
            .WithMessage("Select a configurable role for this operation.");
        RuleFor(request => request.Allowed).NotNull();
    }
}

public sealed record UpdateWorkflowRulesRequest(bool? RequireAdmissionRecommendation, bool? RequireIndependentEnrollmentConfirmation);

public sealed class UpdateWorkflowRulesValidator : AbstractValidator<UpdateWorkflowRulesRequest>
{
    public UpdateWorkflowRulesValidator()
    {
        RuleFor(request => request.RequireAdmissionRecommendation).NotNull();
        RuleFor(request => request.RequireIndependentEnrollmentConfirmation).NotNull();
    }
}
