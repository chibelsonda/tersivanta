using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Scheduling.Requests;
using Tersivanta.Api.Features.Scheduling.Responses;
using Tersivanta.Api.Features.Scheduling.Services;

namespace Tersivanta.Api.Features.Scheduling.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,scheduler,faculty"), Route("api/v1/scheduling")]
public sealed class SchedulingController(SchedulingService service) : BaseApiController
{
    [HttpGet("options"), Authorize(Roles = "admin,registrar,scheduler")]
    public async Task<IActionResult> Options(CancellationToken cancellationToken) => OkResponse(await service.OptionsAsync(User, cancellationToken));

    [HttpPost("rooms"), Authorize(Roles = "admin,registrar,scheduler")]
    public async Task<IActionResult> CreateRoom(CreateClassroomRequest request, IValidator<CreateClassroomRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateRoomAsync(User, request, cancellationToken));
    }

    [HttpPost("offerings"), Authorize(Roles = "admin,registrar,scheduler")]
    public async Task<IActionResult> CreateOffering(CreateClassOfferingRequest request, IValidator<CreateClassOfferingRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateOfferingAsync(User, request, cancellationToken));
    }

    [HttpGet("offerings")]
    [ProducesResponseType<ApiResponse<SchedulingOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOfferings(CancellationToken cancellationToken) => OkResponse(await service.GetAsync(User, cancellationToken));

    [HttpPost("offerings/{publicId:guid}/schedule")]
    [Authorize(Roles = "admin,registrar,scheduler")]
    [ProducesResponseType<ApiResponse<ScheduledOfferingResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateSchedule(Guid publicId, UpdateOfferingScheduleRequest request, IValidator<UpdateOfferingScheduleRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.UpdateAsync(User, publicId, request, cancellationToken), "Class schedule updated.");
    }
}
