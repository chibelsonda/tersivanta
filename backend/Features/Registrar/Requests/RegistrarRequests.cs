using FluentValidation;

namespace Tersivanta.Api.Features.Registrar.Requests;

public sealed record CreateDocumentRequestRequest(
    Guid StudentPublicId,
    string DocumentType,
    string Purpose);

public sealed class CreateDocumentRequestRequestValidator : AbstractValidator<CreateDocumentRequestRequest>
{
    public CreateDocumentRequestRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.DocumentType).NotEmpty().MaximumLength(80);
        RuleFor(request => request.Purpose).NotEmpty().MaximumLength(250);
    }
}

public sealed record IssueDocumentRequest(string? Notes);

public sealed class IssueDocumentRequestValidator : AbstractValidator<IssueDocumentRequest>
{
    public IssueDocumentRequestValidator() => RuleFor(request => request.Notes).MaximumLength(500);
}
