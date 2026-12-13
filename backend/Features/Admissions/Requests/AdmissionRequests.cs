using FluentValidation;

namespace Tersivanta.Api.Features.Admissions.Requests;

public sealed record DecideAdmissionRequest(string Decision, string? Reason)
{
    public string? CanonicalDecision => Decision?.Trim().ToUpperInvariant() switch
    {
        "ACCEPTED" => "Accepted",
        "CONDITIONALLYACCEPTED" => "ConditionallyAccepted",
        "WAITLISTED" => "Waitlisted",
        "REJECTED" => "Rejected",
        _ => null,
    };
}

public sealed class DecideAdmissionRequestValidator : AbstractValidator<DecideAdmissionRequest>
{
    public DecideAdmissionRequestValidator()
    {
        RuleFor(request => request.Decision)
            .Must((request, _) => request.CanonicalDecision != null)
            .WithMessage("Decision must be Accepted, ConditionallyAccepted, Waitlisted or Rejected.");
        RuleFor(request => request.Reason)
            .NotEmpty()
            .When(request => request.CanonicalDecision is "Rejected" or "ConditionallyAccepted")
            .WithMessage("Explain the rejection or the conditions the applicant must satisfy.");
        RuleFor(request => request.Reason).MaximumLength(500);
    }
}

public sealed record CreateAdmissionDocumentRequest(string DocumentType, string FileName, string? Notes);

public sealed class CreateAdmissionDocumentRequestValidator : AbstractValidator<CreateAdmissionDocumentRequest>
{
    public CreateAdmissionDocumentRequestValidator()
    {
        RuleFor(request => request.DocumentType).NotEmpty().MaximumLength(100);
        RuleFor(request => request.FileName).NotEmpty().MaximumLength(255);
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}

public sealed record UpdateAdmissionDocumentRequest(string Status, string? Notes);

public sealed class UpdateAdmissionDocumentRequestValidator : AbstractValidator<UpdateAdmissionDocumentRequest>
{
    public UpdateAdmissionDocumentRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => new[] { "Submitted", "Verified", "Rejected" }.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Submitted, Verified or Rejected.");
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}

public sealed record CreateAdmissionExamRequest(string ExamType, DateTime ScheduledAtUtc);

public sealed class CreateAdmissionExamRequestValidator : AbstractValidator<CreateAdmissionExamRequest>
{
    public CreateAdmissionExamRequestValidator()
    {
        RuleFor(request => request.ExamType).NotEmpty().MaximumLength(100);
        RuleFor(request => request.ScheduledAtUtc).GreaterThan(DateTime.UtcNow.AddMinutes(-5));
    }
}

public sealed record RecordAdmissionExamResultRequest(string Status, decimal? Score, string? Notes);

public sealed class RecordAdmissionExamResultRequestValidator : AbstractValidator<RecordAdmissionExamResultRequest>
{
    public RecordAdmissionExamResultRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => new[] { "Scheduled", "Completed", "Failed", "No show" }.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Scheduled, Completed, Failed or No show.");
        RuleFor(request => request.Score).InclusiveBetween(0, 100).When(request => request.Score.HasValue);
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}

public sealed record CreateAdmissionInterviewRequest(string Interviewer, DateTime ScheduledAtUtc);

public sealed class CreateAdmissionInterviewRequestValidator : AbstractValidator<CreateAdmissionInterviewRequest>
{
    public CreateAdmissionInterviewRequestValidator()
    {
        RuleFor(request => request.Interviewer).NotEmpty().MaximumLength(160);
        RuleFor(request => request.ScheduledAtUtc).GreaterThan(DateTime.UtcNow.AddMinutes(-5));
    }
}

public sealed record RecordAdmissionInterviewResultRequest(string Status, int? Rating, string? Notes);

public sealed class RecordAdmissionInterviewResultRequestValidator : AbstractValidator<RecordAdmissionInterviewResultRequest>
{
    public RecordAdmissionInterviewResultRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => new[] { "Scheduled", "Completed", "No show" }.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Scheduled, Completed or No show.");
        RuleFor(request => request.Rating).InclusiveBetween(1, 5).When(request => request.Rating.HasValue);
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}
