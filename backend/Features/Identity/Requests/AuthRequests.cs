using FluentValidation;

namespace Tersivanta.Api.Features.Identity.Requests;

public sealed record LoginRequest(string Email, string Password, string? MfaCode = null);

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(request => request.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(request => request.MfaCode).Matches("^\\d{6}$").When(request => !string.IsNullOrWhiteSpace(request.MfaCode));
    }
}

public sealed record RefreshRequest(string RefreshToken);

public sealed class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator() => RuleFor(request => request.RefreshToken).NotEmpty().MinimumLength(40).MaximumLength(256);
}

public sealed record RevokeRefreshSessionRequest(string RefreshToken);

public sealed class RevokeRefreshSessionRequestValidator : AbstractValidator<RevokeRefreshSessionRequest>
{
    public RevokeRefreshSessionRequestValidator() => RuleFor(request => request.RefreshToken).NotEmpty().MinimumLength(40).MaximumLength(256);
}

public sealed record RequestPasswordResetRequest(string Email);

public sealed class RequestPasswordResetRequestValidator : AbstractValidator<RequestPasswordResetRequest>
{
    public RequestPasswordResetRequestValidator() => RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(320);
}

public sealed record ResetPasswordRequest(string Token, string NewPassword);

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(request => request.Token).NotEmpty().MinimumLength(40).MaximumLength(256);
        RuleFor(request => request.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(128);
    }
}

public sealed record VerifyEmailRequest(string Token);

public sealed class VerifyEmailRequestValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailRequestValidator() => RuleFor(request => request.Token).NotEmpty().MinimumLength(40).MaximumLength(256);
}

public sealed record ResendEmailVerificationRequest(string Email);

public sealed class ResendEmailVerificationRequestValidator : AbstractValidator<ResendEmailVerificationRequest>
{
    public ResendEmailVerificationRequestValidator() => RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(320);
}

public sealed record MfaCodeRequest(string Code);

public sealed class MfaCodeRequestValidator : AbstractValidator<MfaCodeRequest>
{
    public MfaCodeRequestValidator() => RuleFor(request => request.Code).NotEmpty().Matches("^\\d{6}$");
}

public sealed record RegisterApplicantRequest(Guid InstitutionPublicId, string FirstName, string LastName, string Email, string Password, string? Phone);

public sealed class RegisterApplicantRequestValidator : AbstractValidator<RegisterApplicantRequest>
{
    public RegisterApplicantRequestValidator()
    {
        RuleFor(request => request.InstitutionPublicId).NotEmpty();
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(request => request.Password).NotEmpty().MinimumLength(12).MaximumLength(128);
        RuleFor(request => request.Phone).MaximumLength(30);
    }
}

public sealed record ActivateStudentAccountRequest(string? MfaCode);

public sealed class ActivateStudentAccountRequestValidator : AbstractValidator<ActivateStudentAccountRequest>
{
    public ActivateStudentAccountRequestValidator() =>
        RuleFor(request => request.MfaCode).Matches("^\\d{6}$").When(request => !string.IsNullOrEmpty(request.MfaCode));
}
