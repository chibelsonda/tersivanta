using FluentValidation;

namespace Tersivanta.Api.Features.Finance.Requests;

public sealed record GenerateAssessmentRequest(
    Guid StudentPublicId,
    Guid AcademicTermPublicId,
    decimal TuitionPerUnit,
    decimal MiscellaneousFee);

public sealed class GenerateAssessmentRequestValidator : AbstractValidator<GenerateAssessmentRequest>
{
    public GenerateAssessmentRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
        RuleFor(request => request.TuitionPerUnit).GreaterThan(0).PrecisionScale(14, 2, false);
        RuleFor(request => request.MiscellaneousFee).GreaterThanOrEqualTo(0).PrecisionScale(14, 2, false);
    }
}

public sealed record PostPaymentRequest(
    Guid StudentPublicId,
    Guid AcademicTermPublicId,
    decimal Amount,
    string Reference,
    string IdempotencyKey);

public sealed class PostPaymentRequestValidator : AbstractValidator<PostPaymentRequest>
{
    public PostPaymentRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
        RuleFor(request => request.Amount).GreaterThan(0).PrecisionScale(14, 2, false);
        RuleFor(request => request.Reference).NotEmpty().MaximumLength(80);
        RuleFor(request => request.IdempotencyKey).NotEmpty().MaximumLength(120);
    }
}

public sealed record CreatePaymentIntentRequest(
    Guid StudentPublicId,
    Guid AcademicTermPublicId,
    decimal Amount,
    string Provider,
    string ExternalPaymentId,
    string IdempotencyKey);

public sealed class CreatePaymentIntentRequestValidator : AbstractValidator<CreatePaymentIntentRequest>
{
    public CreatePaymentIntentRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
        RuleFor(request => request.Amount).GreaterThan(0).PrecisionScale(14, 2, false);
        RuleFor(request => request.Provider).NotEmpty().MaximumLength(40);
        RuleFor(request => request.ExternalPaymentId).NotEmpty().MaximumLength(120);
        RuleFor(request => request.IdempotencyKey).NotEmpty().MaximumLength(120);
    }
}

public sealed record PaymentWebhookRequest(
    string ExternalPaymentId,
    string Status,
    decimal Amount,
    string? FailureReason);

public sealed class PaymentWebhookRequestValidator : AbstractValidator<PaymentWebhookRequest>
{
    public PaymentWebhookRequestValidator()
    {
        RuleFor(request => request.ExternalPaymentId).NotEmpty().MaximumLength(120);
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => new[] { "Completed", "Failed" }.Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Completed or Failed.");
        RuleFor(request => request.Amount).GreaterThan(0).PrecisionScale(14, 2, false);
        RuleFor(request => request.FailureReason).MaximumLength(500);
    }
}
