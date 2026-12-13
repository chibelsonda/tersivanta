using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Graduation.Requests;
using Tersivanta.Api.Features.Graduation.Responses;
using Tersivanta.Api.Features.Graduation.Services;

namespace Tersivanta.Api.Features.Graduation.Controllers;

[ApiController, Authorize(Roles = "registrar,admin"), Route("api/v1/graduation")]
public sealed class GraduationController(GraduationService service) : BaseApiController
{
    [HttpGet("overview")]
    [ProducesResponseType<ApiResponse<GraduationOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, cancellationToken));

    [HttpPost("students/{studentPublicId:guid}/nstp")]
    [ProducesResponseType<ApiResponse<NstpRecordResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpsertNstp(Guid studentPublicId, UpsertNstpRequest request, IValidator<UpsertNstpRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpsertNstpAsync(User, studentPublicId, request, cancellationToken), "NSTP record saved.");
    }

    [HttpPost("students/{studentPublicId:guid}/evaluate")]
    [ProducesResponseType<ApiResponse<GraduationEvaluationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Evaluate(Guid studentPublicId, CancellationToken cancellationToken) => OkResponse(await service.EvaluateAsync(User, studentPublicId, cancellationToken), "Graduation evaluation completed.");

    [HttpPost("students/{studentPublicId:guid}/approval")]
    [ProducesResponseType<ApiResponse<GraduationApprovalResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> RequestApproval(Guid studentPublicId, RequestGraduationApprovalRequest request, IValidator<RequestGraduationApprovalRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.RequestApprovalAsync(User, studentPublicId, request, cancellationToken), "Graduation approval requested.");
    }

    [Authorize(Policy = WorkflowPermissions.DecideGraduation)]
    [HttpPost("approvals/{publicId:guid}/decision")]
    [ProducesResponseType<ApiResponse<GraduationApprovalResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DecideApproval(Guid publicId, DecideGraduationApprovalRequest request, IValidator<DecideGraduationApprovalRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.DecideApprovalAsync(User, publicId, request, cancellationToken), "Graduation approval decision recorded.");
    }
}
