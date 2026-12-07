using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Services.Requests;
using Tersivanta.Api.Features.Services.Responses;
using Tersivanta.Api.Features.Services.Services;

namespace Tersivanta.Api.Features.Services.Controllers;

[ApiController, Authorize(Roles = "registrar,admin,student_services"), Route("api/v1/services")]
public sealed class ServicesController(ServiceDeskService service) : BaseApiController
{
    [HttpGet("overview")]
    [ProducesResponseType<ApiResponse<ServiceOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, cancellationToken));

    [HttpPost("requests")]
    [ProducesResponseType<ApiResponse<ServiceRequestResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRequest(CreateServiceRequestRequest request, IValidator<CreateServiceRequestRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateRequestAsync(User, request, cancellationToken));
    }

    [HttpPost("requests/{publicId:guid}/status")]
    [ProducesResponseType<ApiResponse<ServiceRequestResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRequest(Guid publicId, UpdateServiceRequestRequest request, IValidator<UpdateServiceRequestRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpdateRequestAsync(User, publicId, request, cancellationToken), "Service request updated.");
    }

    [HttpPost("clearances")]
    [ProducesResponseType<ApiResponse<ClearanceResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateClearance(CreateClearanceRequest request, IValidator<CreateClearanceRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateClearanceAsync(User, request, cancellationToken));
    }

    [HttpPost("clearances/{publicId:guid}/clear")]
    [ProducesResponseType<ApiResponse<ClearanceResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Clear(Guid publicId, ClearClearanceRequest request, IValidator<ClearClearanceRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.ClearAsync(User, publicId, request, cancellationToken), "Clearance marked as cleared.");
    }

    [HttpPost("announcements")]
    [ProducesResponseType<ApiResponse<ServiceAnnouncementResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAnnouncement(CreateAnnouncementRequest request, IValidator<CreateAnnouncementRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateAnnouncementAsync(User, request, cancellationToken), "Announcement saved as draft.");
    }

    [HttpPost("announcements/{publicId:guid}/publish")]
    [ProducesResponseType<ApiResponse<ServiceAnnouncementResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PublishAnnouncement(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.PublishAnnouncementAsync(User, publicId, cancellationToken), "Announcement published.");
}
