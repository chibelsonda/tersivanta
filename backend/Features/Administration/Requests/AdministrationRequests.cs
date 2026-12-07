using FluentValidation;

namespace Tersivanta.Api.Features.Administration.Requests;

public sealed record UpdateUserAccessRequest(string Role, bool IsActive);

public sealed class UpdateUserAccessRequestValidator : AbstractValidator<UpdateUserAccessRequest>
{
    private static readonly string[] Roles = [
        "admin",
        "registrar",
        "admission_officer",
        "faculty",
        "scheduler",
        "accounting",
        "scholarship_officer",
        "student_services",
    ];

    public UpdateUserAccessRequestValidator()
    {
        RuleFor(request => request.Role)
            .NotEmpty()
            .Must(role => Roles.Contains(role.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Select a supported institution role.");
    }
}
