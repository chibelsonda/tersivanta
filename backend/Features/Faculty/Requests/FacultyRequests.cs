using FluentValidation;

namespace Tersivanta.Api.Features.Faculty.Requests;

public sealed record AssignFacultyRequest(Guid FacultyPublicId);

public sealed class AssignFacultyRequestValidator : AbstractValidator<AssignFacultyRequest>
{
    public AssignFacultyRequestValidator() => RuleFor(request => request.FacultyPublicId).NotEmpty();
}

public sealed record UpdateGradeRequest(decimal Grade, string? Remarks);

public sealed class UpdateGradeRequestValidator : AbstractValidator<UpdateGradeRequest>
{
    public UpdateGradeRequestValidator()
    {
        RuleFor(request => request.Grade).InclusiveBetween(0, 100);
        RuleFor(request => request.Remarks).MaximumLength(500);
    }
}

public sealed record CreateGradeCorrectionRequest(decimal ProposedGrade, string? ProposedRemarks, string Reason);

public sealed class CreateGradeCorrectionRequestValidator : AbstractValidator<CreateGradeCorrectionRequest>
{
    public CreateGradeCorrectionRequestValidator()
    {
        RuleFor(request => request.ProposedGrade).InclusiveBetween(0, 100);
        RuleFor(request => request.ProposedRemarks).MaximumLength(500);
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed record DecideGradeCorrectionRequest(string Decision, string? Reason);

public sealed class DecideGradeCorrectionRequestValidator : AbstractValidator<DecideGradeCorrectionRequest>
{
    public DecideGradeCorrectionRequestValidator()
    {
        RuleFor(request => request.Decision)
            .NotEmpty()
            .Must(decision => new[] { "Approved", "Rejected" }.Contains(decision, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Decision must be Approved or Rejected.");
        RuleFor(request => request.Reason).MaximumLength(500);
    }
}
