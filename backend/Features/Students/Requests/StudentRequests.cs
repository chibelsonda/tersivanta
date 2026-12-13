using FluentValidation;

namespace Tersivanta.Api.Features.Students.Requests;

public sealed record StudentDirectoryQuery(string? Search, string? Status, Guid? CampusPublicId, Guid? ProgramPublicId, string? Sort, int Page = 1, int PageSize = 25);

public sealed record CreateStudentRequest(string StudentNumber, string FirstName, string LastName, string Email, Guid CampusPublicId, Guid ProgramPublicId, string YearLevel);

public sealed class CreateStudentRequestValidator : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentRequestValidator()
    {
        RuleFor(request => request.StudentNumber).NotEmpty().MaximumLength(40);
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(request => request.CampusPublicId).NotEmpty();
        RuleFor(request => request.ProgramPublicId).NotEmpty();
        RuleFor(request => request.YearLevel).NotEmpty().MaximumLength(40);
    }
}

public sealed record TransferStudentRequest(Guid CampusPublicId, Guid ProgramPublicId, string Reason);

public sealed class TransferStudentRequestValidator : AbstractValidator<TransferStudentRequest>
{
    public TransferStudentRequestValidator()
    {
        RuleFor(request => request.CampusPublicId).NotEmpty();
        RuleFor(request => request.ProgramPublicId).NotEmpty();
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed record CreditStudentSubjectRequest(Guid SubjectPublicId, string Origin, string Reference);

public sealed class CreditStudentSubjectRequestValidator : AbstractValidator<CreditStudentSubjectRequest>
{
    public CreditStudentSubjectRequestValidator()
    {
        RuleFor(request => request.SubjectPublicId).NotEmpty();
        RuleFor(request => request.Origin).NotEmpty().MaximumLength(160);
        RuleFor(request => request.Reference).NotEmpty().MaximumLength(160);
    }
}
