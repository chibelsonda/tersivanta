using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Faculty.Requests;
using Tersivanta.Api.Features.Faculty.Responses;
using Tersivanta.Api.Features.Faculty.Services;

namespace Tersivanta.Api.Features.Faculty.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,faculty"), Route("api/v1/faculty")]
public sealed class FacultyController(FacultyGradingService service) : BaseApiController
{
    [HttpGet("grading/overview")]
    [ProducesResponseType<ApiResponse<GradingOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, cancellationToken));

    [HttpPost("offerings/{offeringPublicId:guid}/assignment")]
    [Authorize(Roles = "admin,registrar")]
    [ProducesResponseType<ApiResponse<GradingOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Assign(Guid offeringPublicId, AssignFacultyRequest request, IValidator<AssignFacultyRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.AssignFacultyAsync(User, offeringPublicId, request, cancellationToken), "Faculty assignment updated.");
    }

    [HttpPost("offerings/{offeringPublicId:guid}/students/{studentPublicId:guid}/grade")]
    [ProducesResponseType<ApiResponse<GradeRecordResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveGrade(Guid offeringPublicId, Guid studentPublicId, UpdateGradeRequest request, IValidator<UpdateGradeRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.SaveGradeAsync(User, offeringPublicId, studentPublicId, request, cancellationToken), "Grade saved.");
    }

    [HttpPost("offerings/{offeringPublicId:guid}/students/{studentPublicId:guid}/grade-corrections")]
    [ProducesResponseType<ApiResponse<GradeCorrectionResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCorrection(Guid offeringPublicId, Guid studentPublicId, CreateGradeCorrectionRequest request, IValidator<CreateGradeCorrectionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateCorrectionAsync(User, offeringPublicId, studentPublicId, request, cancellationToken), "Grade correction submitted for review.");
    }

    [Authorize(Policy = WorkflowPermissions.DecideGradeCorrection)]
    [HttpPost("grade-corrections/{publicId:guid}/decision")]
    [ProducesResponseType<ApiResponse<GradeCorrectionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DecideCorrection(Guid publicId, DecideGradeCorrectionRequest request, IValidator<DecideGradeCorrectionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.DecideCorrectionAsync(User, publicId, request, cancellationToken), "Grade correction decision recorded.");
    }

    [HttpPost("offerings/{offeringPublicId:guid}/submit")]
    [Authorize(Roles = "admin,registrar,faculty")]
    [ProducesResponseType<ApiResponse<GradingActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(Guid offeringPublicId, CancellationToken cancellationToken) => OkResponse(await service.SubmitAsync(User, offeringPublicId, cancellationToken), "Grades submitted for review.");

    [HttpPost("offerings/{offeringPublicId:guid}/approve")]
    [Authorize(Policy = WorkflowPermissions.ApproveGrades)]
    [ProducesResponseType<ApiResponse<GradingActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Approve(Guid offeringPublicId, CancellationToken cancellationToken) => OkResponse(await service.ApproveAsync(User, offeringPublicId, cancellationToken), "Grades approved.");

    [HttpPost("offerings/{offeringPublicId:guid}/publish")]
    [Authorize(Policy = WorkflowPermissions.PublishGrades)]
    [ProducesResponseType<ApiResponse<GradingActionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Publish(Guid offeringPublicId, CancellationToken cancellationToken) => OkResponse(await service.PublishAsync(User, offeringPublicId, cancellationToken), "Grades published.");
}
