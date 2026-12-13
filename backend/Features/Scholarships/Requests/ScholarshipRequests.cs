using FluentValidation;

namespace Tersivanta.Api.Features.Scholarships.Requests;

public sealed record CreateScholarshipApplicationRequest(Guid StudentPublicId, Guid ScholarshipProgramPublicId, Guid AcademicTermPublicId, string? Notes, bool IsRenewal = false);

public sealed class CreateScholarshipApplicationRequestValidator : AbstractValidator<CreateScholarshipApplicationRequest>
{
    public CreateScholarshipApplicationRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.ScholarshipProgramPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}

public sealed record DecideScholarshipApplicationRequest(string Decision, decimal? AwardAmount, string? Reason);

public sealed class DecideScholarshipApplicationRequestValidator : AbstractValidator<DecideScholarshipApplicationRequest>
{
    public DecideScholarshipApplicationRequestValidator()
    {
        RuleFor(request => request.Decision)
            .NotEmpty()
            .Must(decision => new[] { "Approved", "Rejected" }.Contains(decision, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Decision must be Approved or Rejected.");
        RuleFor(request => request.AwardAmount)
            .NotNull()
            .GreaterThan(0).PrecisionScale(14, 2, false)
            .When(request => request.Decision.Equals("Approved", StringComparison.OrdinalIgnoreCase));
        RuleFor(request => request.Reason).NotEmpty().When(request => request.Decision.Equals("Rejected", StringComparison.OrdinalIgnoreCase));
        RuleFor(request => request.Reason).MaximumLength(500);
    }
}

public sealed record CreateScholarshipAllocationRequest(
    decimal Amount,
    string AllocationType,
    string Reference,
    string IdempotencyKey);

public sealed class CreateScholarshipAllocationRequestValidator : AbstractValidator<CreateScholarshipAllocationRequest>
{
    public CreateScholarshipAllocationRequestValidator()
    {
        RuleFor(request => request.Amount).GreaterThan(0).PrecisionScale(14, 2, false);
        RuleFor(request => request.AllocationType)
            .NotEmpty()
            .Must(type => new[] { "Tuition", "Stipend" }.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Allocation type must be Tuition or Stipend.");
        RuleFor(request => request.Reference).NotEmpty().MaximumLength(120);
        RuleFor(request => request.IdempotencyKey).NotEmpty().MaximumLength(120);
    }
}

public sealed record SaveScholarshipPolicyRequest(Guid? ProgramPublicId, string Code, string Name, string Description, decimal MaximumAward,
    bool AllowStacking, bool CoversTuition, bool CoversStipend, bool AllowRenewal, decimal? QualifyingGrade);

public sealed class SaveScholarshipPolicyRequestValidator : AbstractValidator<SaveScholarshipPolicyRequest>
{
    public SaveScholarshipPolicyRequestValidator()
    {
        RuleFor(request => request.Code).NotEmpty().MaximumLength(24);
        RuleFor(request => request.Name).NotEmpty().MaximumLength(160);
        RuleFor(request => request.Description).MaximumLength(500);
        RuleFor(request => request.MaximumAward).GreaterThan(0).PrecisionScale(14, 2, false);
        RuleFor(request => request.QualifyingGrade).InclusiveBetween(0, 100);
        RuleFor(request => request).Must(request => request.CoversTuition || request.CoversStipend).WithMessage("Select at least one covered benefit.");
    }
}
