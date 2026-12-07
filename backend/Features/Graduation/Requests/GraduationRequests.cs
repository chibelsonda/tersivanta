using FluentValidation;

namespace Tersivanta.Api.Features.Graduation.Requests;

public sealed record UpsertNstpRequest(
    string Component,
    decimal Units,
    string Status,
    string? Notes);

public sealed class UpsertNstpRequestValidator : AbstractValidator<UpsertNstpRequest>
{
    private static readonly string[] Components = ["ROTC", "CWTS", "LTS"];
    private static readonly string[] Statuses = ["In progress", "Completed"];

    public UpsertNstpRequestValidator()
    {
        RuleFor(request => request.Component)
            .NotEmpty()
            .Must(component => Components.Contains(component.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Component must be ROTC, CWTS or LTS.");
        RuleFor(request => request.Units)
            .GreaterThan(0)
            .LessThanOrEqualTo(6);
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => Statuses.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be In progress or Completed.");
        RuleFor(request => request.Notes).MaximumLength(500);
    }
}

public sealed record RequestGraduationApprovalRequest(string? Notes);

public sealed class RequestGraduationApprovalRequestValidator : AbstractValidator<RequestGraduationApprovalRequest>
{
    public RequestGraduationApprovalRequestValidator() => RuleFor(request => request.Notes).MaximumLength(500);
}

public sealed record DecideGraduationApprovalRequest(string Decision, string? Reason);

public sealed class DecideGraduationApprovalRequestValidator : AbstractValidator<DecideGraduationApprovalRequest>
{
    public DecideGraduationApprovalRequestValidator()
    {
        RuleFor(request => request.Decision)
            .NotEmpty()
            .Must(decision => new[] { "Approved", "Rejected" }.Contains(decision, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Decision must be Approved or Rejected.");
        RuleFor(request => request.Reason).MaximumLength(500);
    }
}
