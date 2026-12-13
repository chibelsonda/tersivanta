using FluentValidation;

namespace Tersivanta.Api.Features.Finance.Requests;

public sealed record GenerateAssessmentRequest(
    Guid StudentPublicId,
    Guid AcademicTermPublicId);

public sealed class GenerateAssessmentRequestValidator : AbstractValidator<GenerateAssessmentRequest>
{
    public GenerateAssessmentRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
    }
}

public sealed record PostPaymentRequest(
    Guid StudentPublicId,
    Guid AcademicTermPublicId,
    decimal Amount,
    string Reference,
    string IdempotencyKey,
    Guid? PaymentMethodPublicId = null);

public sealed class PostPaymentRequestValidator : AbstractValidator<PostPaymentRequest>
{
    public PostPaymentRequestValidator()
    {
        RuleFor(request => request.StudentPublicId).NotEmpty();
        RuleFor(request => request.AcademicTermPublicId).NotEmpty();
        RuleFor(request => request.Amount).GreaterThan(0).PrecisionScale(14, 2, false);
        RuleFor(request => request.Reference).NotEmpty().MaximumLength(80);
        RuleFor(request => request.IdempotencyKey).NotEmpty().MaximumLength(120);
        RuleFor(request => request.PaymentMethodPublicId).NotEqual(Guid.Empty);
    }
}

public sealed record SavePaymentMethodRequest(Guid? PublicId, string Name, bool? IsActive);

public sealed class SavePaymentMethodValidator : AbstractValidator<SavePaymentMethodRequest>
{
    public SavePaymentMethodValidator()
    {
        RuleFor(request => request.PublicId).NotEqual(Guid.Empty);
        RuleFor(request => request.Name).NotEmpty().MaximumLength(80);
        RuleFor(request => request.IsActive).NotNull();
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

public sealed record SetTuitionFeeScheduleRequest(Guid? ProgramPublicId, decimal TuitionPerUnit, decimal FixedTuition, decimal MiscellaneousFee);

public sealed class SetTuitionFeeScheduleRequestValidator : AbstractValidator<SetTuitionFeeScheduleRequest>
{
    public SetTuitionFeeScheduleRequestValidator()
    {
        RuleFor(request => request.TuitionPerUnit).GreaterThanOrEqualTo(0).LessThanOrEqualTo(1_000_000).PrecisionScale(14, 2, false);
        RuleFor(request => request.FixedTuition).GreaterThanOrEqualTo(0).LessThanOrEqualTo(100_000_000).PrecisionScale(14, 2, false);
        RuleFor(request => request.MiscellaneousFee).GreaterThanOrEqualTo(0).LessThanOrEqualTo(100_000_000).PrecisionScale(14, 2, false);
    }
}

public sealed record PaymentCorrectionRequest(decimal? Amount, string Reason, string IdempotencyKey);

public sealed class PaymentCorrectionRequestValidator : AbstractValidator<PaymentCorrectionRequest>
{
    public PaymentCorrectionRequestValidator()
    {
        RuleFor(request => request.Amount!.Value).GreaterThan(0).PrecisionScale(14, 2, false).When(request => request.Amount.HasValue);
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(400);
        RuleFor(request => request.IdempotencyKey).NotEmpty().MaximumLength(120);
    }
}

public sealed record InstallmentInput(DateOnly DueOn, decimal Amount);
public sealed record SetInstallmentsRequest(IReadOnlyList<InstallmentInput> Installments);

public sealed class SetInstallmentsRequestValidator : AbstractValidator<SetInstallmentsRequest>
{
    public SetInstallmentsRequestValidator()
    {
        RuleFor(request => request.Installments).NotNull().Must(items => items is { Count: <= 12 });
        RuleForEach(request => request.Installments).ChildRules(item =>
        {
            item.RuleFor(installment => installment.DueOn).NotEmpty();
            item.RuleFor(installment => installment.Amount).GreaterThan(0).PrecisionScale(14, 2, false);
        });
    }
}
