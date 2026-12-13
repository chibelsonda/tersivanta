using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Features.Admissions.Requests;
using Tersivanta.Api.Features.Admissions.Responses;
using Tersivanta.Api.Features.Admissions.Services;

namespace Tersivanta.Api.Features.Admissions.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,admission_officer"), Route("api/v1/admissions")]
public sealed class AdmissionsController(AdmissionService service, AdmissionConfigurationService configuration) : BaseApiController
{
    [HttpGet("settings"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Settings([FromQuery] Guid? termPublicId, CancellationToken cancellationToken) =>
        OkResponse(await configuration.GetAsync(User, termPublicId, cancellationToken));

    [HttpPut("settings/requirements"), Authorize(Roles = "admin")]
    public async Task<IActionResult> SaveRequirement(SaveAdmissionRequirementRequest request, IValidator<SaveAdmissionRequirementRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await configuration.SaveRequirementAsync(User, request, cancellationToken));
    }

    [HttpPut("settings/quotas"), Authorize(Roles = "admin")]
    public async Task<IActionResult> SaveQuota(SetAdmissionQuotaRequest request, IValidator<SetAdmissionQuotaRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await configuration.SaveQuotaAsync(User, request, cancellationToken));
    }

    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<AdmissionListItemResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default) => OkResponse(await service.ListAsync(User, page, pageSize, cancellationToken));

    [HttpGet("{publicId:guid}")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(User, publicId, cancellationToken);
        return result is null ? NotFoundResponse<object>("Admission application not found.") : OkResponse(result);
    }

    [HttpPost("{publicId:guid}/requirements/{requirementPublicId:guid}/verify")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyRequirement(Guid publicId, Guid requirementPublicId,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] VerifyAdmissionRequirementRequest? request,
        IValidator<VerifyAdmissionRequirementRequest> validator, CancellationToken cancellationToken)
    {
        if (request is not null) await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.VerifyRequirementAsync(User, publicId, requirementPublicId, request?.Note, cancellationToken), "Requirement verified.");
    }

    [HttpPost("{publicId:guid}/recommendation"), Authorize(Policy = WorkflowPermissions.RecommendAdmission)]
    public async Task<IActionResult> Recommend(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await service.RecommendAcceptanceAsync(User, publicId, cancellationToken), "Acceptance recommendation recorded.");

    [HttpPost("{publicId:guid}/decision"), Authorize(Policy = WorkflowPermissions.DecideAdmission)]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Decide(Guid publicId, DecideAdmissionRequest request, IValidator<DecideAdmissionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.DecideAsync(User, publicId, request, cancellationToken), "Admission decision recorded.");
    }

    [HttpPost("{publicId:guid}/documents")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateDocument(Guid publicId, CreateAdmissionDocumentRequest request, IValidator<CreateAdmissionDocumentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateDocumentAsync(User, publicId, request, cancellationToken), "Admission document recorded.");
    }

    [HttpPost("{publicId:guid}/files"), RequestSizeLimit(AdmissionService.MaxDocumentBytes + 65536)]
    public async Task<IActionResult> Upload(Guid publicId, [FromForm] string documentType, IFormFile file, CancellationToken cancellationToken) =>
        CreatedResponse(await service.UploadDocumentAsync(User, publicId, documentType, file, cancellationToken));

    [HttpGet("{publicId:guid}/files/{filePublicId:guid}")]
    public async Task<IActionResult> Download(Guid publicId, Guid filePublicId, CancellationToken cancellationToken)
    {
        var document = await service.DownloadDocumentAsync(User, publicId, filePublicId, cancellationToken);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(document.Content, document.ContentType, document.FileName);
    }

    [HttpPost("{publicId:guid}/documents/{documentPublicId:guid}/status")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateDocument(Guid publicId, Guid documentPublicId, UpdateAdmissionDocumentRequest request, IValidator<UpdateAdmissionDocumentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpdateDocumentAsync(User, publicId, documentPublicId, request, cancellationToken), "Admission document updated.");
    }

    [HttpPost("{publicId:guid}/exams")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> ScheduleExam(Guid publicId, CreateAdmissionExamRequest request, IValidator<CreateAdmissionExamRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.ScheduleExamAsync(User, publicId, request, cancellationToken), "Admission exam scheduled.");
    }

    [HttpPost("{publicId:guid}/exams/{examPublicId:guid}/result")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RecordExamResult(Guid publicId, Guid examPublicId, RecordAdmissionExamResultRequest request, IValidator<RecordAdmissionExamResultRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.RecordExamResultAsync(User, publicId, examPublicId, request, cancellationToken), "Admission exam result recorded.");
    }

    [HttpPost("{publicId:guid}/interviews")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> ScheduleInterview(Guid publicId, CreateAdmissionInterviewRequest request, IValidator<CreateAdmissionInterviewRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.ScheduleInterviewAsync(User, publicId, request, cancellationToken), "Admission interview scheduled.");
    }

    [HttpPost("{publicId:guid}/interviews/{interviewPublicId:guid}/result")]
    [ProducesResponseType<ApiResponse<AdmissionDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RecordInterviewResult(Guid publicId, Guid interviewPublicId, RecordAdmissionInterviewResultRequest request, IValidator<RecordAdmissionInterviewResultRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.RecordInterviewResultAsync(User, publicId, interviewPublicId, request, cancellationToken), "Admission interview result recorded.");
    }
}
