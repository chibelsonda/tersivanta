using FluentValidation;

namespace Tersivanta.Api.Features.Academic.Requests;

public sealed record AddCurriculumCourseRequest(
    Guid ProgramPublicId,
    Guid SubjectPublicId,
    string YearLevel,
    int Semester,
    bool IsRequired = true,
    int Sequence = 0);

public sealed class AddCurriculumCourseRequestValidator : AbstractValidator<AddCurriculumCourseRequest>
{
    public AddCurriculumCourseRequestValidator()
    {
        RuleFor(request => request.ProgramPublicId).NotEmpty();
        RuleFor(request => request.SubjectPublicId).NotEmpty();
        RuleFor(request => request.YearLevel).NotEmpty().MaximumLength(40);
        RuleFor(request => request.Semester).InclusiveBetween(1, 3);
        RuleFor(request => request.Sequence).GreaterThanOrEqualTo(0);
    }
}

public sealed record AddSubjectPrerequisiteRequest(Guid SubjectPublicId, Guid PrerequisiteSubjectPublicId);

public sealed class AddSubjectPrerequisiteRequestValidator : AbstractValidator<AddSubjectPrerequisiteRequest>
{
    public AddSubjectPrerequisiteRequestValidator()
    {
        RuleFor(request => request.SubjectPublicId).NotEmpty();
        RuleFor(request => request.PrerequisiteSubjectPublicId).NotEmpty();
        RuleFor(request => request)
            .Must(request => request.SubjectPublicId != request.PrerequisiteSubjectPublicId)
            .WithMessage("A subject cannot be its own prerequisite.");
    }
}
