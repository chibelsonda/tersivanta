using FluentValidation;

namespace Tersivanta.Api.Features.Administration.Requests;

public sealed record CreateOrganizationUnitRequest(string Type, string Code, string Name, Guid? ParentPublicId);

public sealed class CreateOrganizationUnitRequestValidator : AbstractValidator<CreateOrganizationUnitRequest>
{
    public CreateOrganizationUnitRequestValidator()
    {
        RuleFor(request => request.Type).Must(type => type is "campus" or "college" or "department");
        RuleFor(request => request.Code).NotEmpty().MaximumLength(24);
        RuleFor(request => request.Name).NotEmpty().MaximumLength(160);
    }
}

public sealed record AssignProgramDepartmentRequest(Guid? DepartmentPublicId);

public sealed record AcademicPolicyRequest(decimal GradeMinimum, decimal GradeMaximum, decimal PassingGrade, bool LowerGradesAreBetter,
    decimal MaximumUnits, decimal RequiredNstpUnits, bool RequireGraduationClearance, decimal? HonorsGrade);

public sealed class AcademicPolicyRequestValidator : AbstractValidator<AcademicPolicyRequest>
{
    public AcademicPolicyRequestValidator()
    {
        RuleFor(request => request.GradeMinimum).InclusiveBetween(0, 100).PrecisionScale(5, 2, false);
        RuleFor(request => request.GradeMaximum).GreaterThan(request => request.GradeMinimum).LessThanOrEqualTo(100).PrecisionScale(5, 2, false);
        RuleFor(request => request.PassingGrade).Must((request, grade) => grade >= request.GradeMinimum && grade <= request.GradeMaximum);
        RuleFor(request => request.MaximumUnits).InclusiveBetween(1, 99).PrecisionScale(5, 2, false);
        RuleFor(request => request.RequiredNstpUnits).InclusiveBetween(0, 99).PrecisionScale(5, 2, false);
        RuleFor(request => request.HonorsGrade).Must((request, grade) => grade is null || (grade >= request.GradeMinimum && grade <= request.GradeMaximum));
    }
}
