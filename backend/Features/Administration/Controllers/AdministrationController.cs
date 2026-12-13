using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Administration.Requests;
using Tersivanta.Api.Features.Administration.Responses;
using Tersivanta.Api.Features.Administration.Services;

namespace Tersivanta.Api.Features.Administration.Controllers;

[ApiController, Authorize(Roles = "admin"), Route("api/v1/administration")]
public sealed class AdministrationController(AdministrationService service, InstitutionSettingsService institution) : BaseApiController
{
    [HttpGet("organization")]
    public async Task<IActionResult> Organization(CancellationToken cancellationToken) => OkResponse(await institution.OrganizationAsync(User, cancellationToken));

    [HttpPost("organization/units")]
    public async Task<IActionResult> CreateUnit(CreateOrganizationUnitRequest request, IValidator<CreateOrganizationUnitRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await institution.CreateAsync(User, request, cancellationToken));
    }

    [HttpPut("organization/programs/{publicId:guid}")]
    public async Task<IActionResult> AssignProgram(Guid publicId, AssignProgramDepartmentRequest request, CancellationToken cancellationToken) =>
        OkResponse(await institution.AssignProgramAsync(User, publicId, request, cancellationToken));

    [HttpGet("academic-policy")]
    public async Task<IActionResult> AcademicPolicy(CancellationToken cancellationToken) => OkResponse(await institution.AcademicPolicyAsync(User, cancellationToken));

    [HttpPut("academic-policy")]
    public async Task<IActionResult> UpdateAcademicPolicy(AcademicPolicyRequest request, IValidator<AcademicPolicyRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await institution.UpdateAcademicPolicyAsync(User, request, cancellationToken));
    }

    [HttpGet("overview")]
    [ProducesResponseType<ApiResponse<AdministrationOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, cancellationToken));

    [HttpPost("users/{publicId:guid}/access")]
    [ProducesResponseType<ApiResponse<AdminUserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateUserAccess(Guid publicId, UpdateUserAccessRequest request, IValidator<UpdateUserAccessRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpdateUserAccessAsync(User, publicId, request, cancellationToken), "User access updated.");
    }

    [HttpPut("users/{publicId:guid}/scope")]
    public async Task<IActionResult> UpdateUserScope(Guid publicId, UpdateUserScopeRequest request, IValidator<UpdateUserScopeRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpdateUserScopeAsync(User, publicId, request, cancellationToken), "User scope updated.");
    }

    [HttpPost("users/provision")]
    [ProducesResponseType<ApiResponse<ProvisionUsersResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ProvisionUsers(ProvisionUsersRequest request, IValidator<ProvisionUsersRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.ProvisionUsersAsync(User, request, cancellationToken), "User provisioning completed.");
    }

    [HttpGet("portal-policy")]
    public async Task<IActionResult> PortalPolicy(CancellationToken cancellationToken) => OkResponse(await service.GetPortalPolicyAsync(User, cancellationToken));

    [HttpPut("portal-policy")]
    public async Task<IActionResult> UpdatePortalPolicy(UpdatePortalPolicyRequest request, CancellationToken cancellationToken) =>
        OkResponse(await service.UpdatePortalPolicyAsync(User, request, cancellationToken));

    [HttpPost("security/mfa-policy")]
    [ProducesResponseType<ApiResponse<MfaPolicyResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMfaPolicy(UpdateMfaPolicyRequest request, CancellationToken cancellationToken) => OkResponse(await service.UpdateMfaPolicyAsync(User, request, cancellationToken), "MFA policy updated.");
}
