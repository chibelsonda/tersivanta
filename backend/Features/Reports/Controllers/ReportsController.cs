using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Reports.Responses;
using Tersivanta.Api.Features.Reports.Services;

namespace Tersivanta.Api.Features.Reports.Controllers;

[ApiController, Authorize(Roles = "registrar,admin"), Route("api/v1/reports")]
public sealed class ReportsController(ReportService service) : BaseApiController
{
    [HttpGet("overview")]
    [ProducesResponseType<ApiResponse<ReportsOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview([FromQuery] Guid? termPublicId, CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, termPublicId, cancellationToken));

    [HttpGet("enrollment.csv")]
    [Produces("text/csv")]
    public async Task<IActionResult> EnrollmentCsv([FromQuery] Guid? termPublicId, CancellationToken cancellationToken)
    {
        var content = await service.ExportEnrollmentCsvAsync(User, termPublicId, cancellationToken);
        return File(content, "text/csv; charset=utf-8", "tersivanta-enrollment-report.csv");
    }
}
