using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Enrollments.Requests;
using Tersivanta.Api.Features.Enrollments.Responses;
using Tersivanta.Api.Features.Enrollments.Services;

namespace Tersivanta.Api.Features.Enrollments.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,student"), Route("api/v1/enrollments")]
public sealed class EnrollmentsController(EnrollmentService service) : BaseApiController
{
    [HttpGet("review"), Authorize(Roles = "admin,registrar")]
    [ProducesResponseType<ApiResponse<PagedResponse<EnrollmentReviewResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Review([FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default) =>
        OkResponse(await service.ListForReviewAsync(User, page, pageSize, cancellationToken));

    [HttpGet("options")]
    [ProducesResponseType<ApiResponse<EnrollmentOptionsResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Options(CancellationToken cancellationToken) => OkResponse(await service.GetOptionsAsync(User, cancellationToken));

    [HttpPost]
    [ProducesResponseType<ApiResponse<EnrollmentResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateEnrollmentRequest request, IValidator<CreateEnrollmentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateDraftAsync(User, request.StudentPublicId, request.AcademicTermPublicId, cancellationToken));
    }

    [HttpGet("{publicId:guid}")]
    [ProducesResponseType<ApiResponse<EnrollmentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(User, publicId, cancellationToken);
        return result is null ? NotFoundResponse<object>("Enrollment not found.") : OkResponse(result);
    }

    [HttpPost("{publicId:guid}/confirm"), Authorize(Policy = WorkflowPermissions.ConfirmEnrollment)]
    [ProducesResponseType<ApiResponse<EnrollmentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Confirm(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.ConfirmAsync(User, publicId, cancellationToken), "Enrollment confirmed.");

    [HttpPost("{publicId:guid}/assessment-preview")]
    public async Task<IActionResult> PreviewAssessment(Guid publicId, QuoteEnrollmentRequest request, IValidator<QuoteEnrollmentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.PreviewAssessmentAsync(User, publicId, request, cancellationToken));
    }

    [HttpPost("{publicId:guid}/validate")]
    [ProducesResponseType<ApiResponse<EnrollmentValidationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Validate(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.ValidateAsync(User, publicId, cancellationToken));

    [HttpPost("{publicId:guid}/submit")]
    [ProducesResponseType<ApiResponse<EnrollmentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.SubmitAsync(User, publicId, cancellationToken), "Enrollment submitted for approval.");

    [HttpPost("{publicId:guid}/approve")]
    [Authorize(Policy = WorkflowPermissions.ApproveEnrollment)]
    [ProducesResponseType<ApiResponse<EnrollmentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Approve(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.ApproveAsync(User, publicId, cancellationToken), "Enrollment approved.");

    [HttpGet("{publicId:guid}/waitlist")]
    public async Task<IActionResult> Waitlist(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await service.WaitlistAsync(User, publicId, cancellationToken));

    [HttpPut("{publicId:guid}/waitlist/{offeringPublicId:guid}")]
    public async Task<IActionResult> JoinWaitlist(Guid publicId, Guid offeringPublicId, CancellationToken cancellationToken) =>
        OkResponse(await service.SetWaitlistAsync(User, publicId, offeringPublicId, true, cancellationToken));

    [HttpDelete("{publicId:guid}/waitlist/{offeringPublicId:guid}")]
    public async Task<IActionResult> LeaveWaitlist(Guid publicId, Guid offeringPublicId, CancellationToken cancellationToken) =>
        OkResponse(await service.SetWaitlistAsync(User, publicId, offeringPublicId, false, cancellationToken));

    [HttpGet("{publicId:guid}/amendments")]
    public async Task<IActionResult> Amendments(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await service.AmendmentsAsync(User, publicId, cancellationToken));

    [HttpPost("{publicId:guid}/amendments"), Authorize(Roles = "admin,registrar")]
    public async Task<IActionResult> Amend(Guid publicId, AmendEnrollmentRequest request, IValidator<AmendEnrollmentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.AmendAsync(User, publicId, request, cancellationToken));
    }

    [HttpPost("{publicId:guid}/cancel"), Authorize(Roles = "admin,registrar")]
    public async Task<IActionResult> Cancel(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await service.CancelAsync(User, publicId, cancellationToken), "Enrollment cancelled.");

    [HttpPost("{publicId:guid}/items")]
    [ProducesResponseType<ApiResponse<EnrollmentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddItem(Guid publicId, AddEnrollmentItemRequest request, IValidator<AddEnrollmentItemRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.AddItemAsync(User, publicId, request.OfferingPublicId, cancellationToken));
    }

    [HttpDelete("{publicId:guid}/items/{itemPublicId:guid}")]
    [ProducesResponseType<ApiResponse<EnrollmentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveItem(Guid publicId, Guid itemPublicId, CancellationToken cancellationToken) => OkResponse(await service.RemoveItemAsync(User, publicId, itemPublicId, cancellationToken));
}
