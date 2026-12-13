using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Dashboard.Services;
using Tersivanta.Api.Features.Dashboard.Responses;

namespace Tersivanta.Api.Features.Dashboard.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,admission_officer,scheduler,accounting,scholarship_officer,student_services,faculty"), Route("api/v1/dashboard")]
public sealed class DashboardController(DashboardService service) : BaseApiController
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<DashboardSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] Guid? campusPublicId, [FromQuery] Guid? termPublicId, CancellationToken cancellationToken) =>
        OkResponse(await service.GetAsync(User, campusPublicId, termPublicId, cancellationToken));
}
