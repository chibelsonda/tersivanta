using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Administration.Requests;
using Tersivanta.Api.Features.Administration.Services;

namespace Tersivanta.Api.Features.Administration.Controllers;

[ApiController, Authorize, Route("api/v1/workflow")]
public sealed class WorkflowAccessController(WorkflowAccessService service) : BaseApiController
{
    [HttpGet("access")]
    public async Task<IActionResult> Access(CancellationToken cancellationToken) =>
        OkResponse(await service.GetAccessAsync(User, cancellationToken));

    [HttpGet("configuration"), Authorize(Policy = WorkflowPermissions.Manage)]
    public async Task<IActionResult> Configuration(CancellationToken cancellationToken) =>
        OkResponse(await service.GetConfigurationAsync(User, cancellationToken));

    [HttpPut("permissions"), Authorize(Policy = WorkflowPermissions.Manage)]
    public async Task<IActionResult> UpdatePermission(UpdateWorkflowPermissionRequest request,
        IValidator<UpdateWorkflowPermissionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpdatePermissionAsync(User, request, cancellationToken), "Workflow access updated.");
    }

    [HttpPut("rules"), Authorize(Policy = WorkflowPermissions.Manage)]
    public async Task<IActionResult> UpdateRules(UpdateWorkflowRulesRequest request,
        IValidator<UpdateWorkflowRulesRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpdateRulesAsync(User, request, cancellationToken), "Approval rules updated.");
    }
}
