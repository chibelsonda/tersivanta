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
public sealed class AdministrationController(AdministrationService service) : BaseApiController
{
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
}
