using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Identity.Requests;
using Tersivanta.Api.Features.Identity.Responses;
using Tersivanta.Api.Features.Identity.Services;

namespace Tersivanta.Api.Features.Identity.Controllers;

[ApiController, Route("api/v1/auth")]
public sealed class AuthController(AuthService service) : BaseApiController
{
    [AllowAnonymous, HttpGet("registration/institutions")]
    public async Task<IActionResult> RegistrationInstitutions(CancellationToken cancellationToken) =>
        OkResponse(await service.GetRegistrationInstitutionsAsync(cancellationToken));

    [AllowAnonymous, HttpPost("registration/applicant")]
    public async Task<IActionResult> RegisterApplicant(RegisterApplicantRequest request, IValidator<RegisterApplicantRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.RegisterApplicantAsync(request, cancellationToken));
    }

    [AllowAnonymous, HttpPost("login")]
    [ProducesResponseType<ApiResponse<LoginResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(LoginRequest request, IValidator<LoginRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.LoginAsync(request, cancellationToken));
    }

    [AllowAnonymous, HttpPost("refresh")]
    [ProducesResponseType<ApiResponse<LoginResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(RefreshRequest request, IValidator<RefreshRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.RefreshAsync(request, cancellationToken));
    }

    [AllowAnonymous, HttpPost("revoke")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Revoke(RevokeRefreshSessionRequest request, IValidator<RevokeRefreshSessionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        await service.RevokeAsync(request, cancellationToken);
        return NoContent();
    }

    [AllowAnonymous, HttpPost("password-reset/request")]
    [ProducesResponseType<ApiResponse<IdentityActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RequestPasswordReset(RequestPasswordResetRequest request, IValidator<RequestPasswordResetRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.RequestPasswordResetAsync(request, cancellationToken));
    }

    [AllowAnonymous, HttpPost("password-reset/confirm")]
    [ProducesResponseType<ApiResponse<IdentityActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, IValidator<ResetPasswordRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        await service.ResetPasswordAsync(request, cancellationToken);
        return OkResponse(new IdentityActionResponse("Your password has been reset. Please sign in with the new password."));
    }

    [AllowAnonymous, HttpPost("email-verification/resend")]
    [ProducesResponseType<ApiResponse<IdentityActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendEmailVerification(ResendEmailVerificationRequest request, IValidator<ResendEmailVerificationRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.ResendEmailVerificationAsync(request, cancellationToken));
    }

    [AllowAnonymous, HttpPost("email-verification/confirm")]
    [ProducesResponseType<ApiResponse<IdentityActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, IValidator<VerifyEmailRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        await service.VerifyEmailAsync(request, cancellationToken);
        return OkResponse(new IdentityActionResponse("Your email address has been verified."));
    }

    [Authorize, HttpGet("mfa/status")]
    [ProducesResponseType<ApiResponse<MfaStatusResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MfaStatus(CancellationToken cancellationToken) => OkResponse(await service.GetMfaStatusAsync(User, cancellationToken));

    [Authorize, HttpPost("mfa/setup")]
    [ProducesResponseType<ApiResponse<MfaSetupResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetupMfa(CancellationToken cancellationToken) => OkResponse(await service.SetupMfaAsync(User, cancellationToken));

    [Authorize, HttpPost("mfa/enable")]
    [ProducesResponseType<ApiResponse<IdentityActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> EnableMfa(MfaCodeRequest request, IValidator<MfaCodeRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        await service.EnableMfaAsync(User, request, cancellationToken);
        return OkResponse(new IdentityActionResponse("Multi-factor authentication is enabled."));
    }

    [Authorize, HttpPost("mfa/disable")]
    [ProducesResponseType<ApiResponse<IdentityActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DisableMfa(MfaCodeRequest request, IValidator<MfaCodeRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        await service.DisableMfaAsync(User, request, cancellationToken);
        return OkResponse(new IdentityActionResponse("Multi-factor authentication is disabled."));
    }
}
