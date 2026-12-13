using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Scholarships.Requests;
using Tersivanta.Api.Features.Scholarships.Responses;
using Tersivanta.Api.Features.Scholarships.Services;

namespace Tersivanta.Api.Features.Scholarships.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,scholarship_officer"), Route("api/v1/scholarships")]
public sealed class ScholarshipController(ScholarshipService service) : BaseApiController
{
    [HttpGet("candidates")]
    public async Task<IActionResult> Candidates(CancellationToken cancellationToken) => OkResponse(await service.CandidatesAsync(User, cancellationToken));

    [HttpGet("programs/{publicId:guid}/policies")]
    public async Task<IActionResult> Policies(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await service.PoliciesAsync(User, publicId, cancellationToken));

    [HttpPost("policies"), Authorize(Roles = "admin,scholarship_officer")]
    public async Task<IActionResult> SavePolicy(SaveScholarshipPolicyRequest request, IValidator<SaveScholarshipPolicyRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.SavePolicyAsync(User, request, cancellationToken));
    }

    [HttpGet("overview")]
    [ProducesResponseType<ApiResponse<ScholarshipOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, cancellationToken));

    [HttpPost("applications")]
    [ProducesResponseType<ApiResponse<ScholarshipApplicationResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateApplication(CreateScholarshipApplicationRequest request, IValidator<CreateScholarshipApplicationRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateApplicationAsync(User, request, cancellationToken), "Scholarship application submitted.");
    }

    [HttpPost("applications/{publicId:guid}/decision"), Authorize(Policy = WorkflowPermissions.DecideScholarship)]
    [ProducesResponseType<ApiResponse<ScholarshipApplicationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Decide(Guid publicId, DecideScholarshipApplicationRequest request, IValidator<DecideScholarshipApplicationRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.DecideAsync(User, publicId, request, cancellationToken), "Scholarship decision recorded.");
    }

    [Authorize(Policy = WorkflowPermissions.AllocateScholarship)]
    [HttpPost("applications/{publicId:guid}/allocations")]
    [ProducesResponseType<ApiResponse<ScholarshipApplicationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Allocate(Guid publicId, CreateScholarshipAllocationRequest request, IValidator<CreateScholarshipAllocationRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.AllocateAsync(User, publicId, request, cancellationToken), "Scholarship allocation recorded.");
    }
}
