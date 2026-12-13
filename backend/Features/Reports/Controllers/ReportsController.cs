using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Reports.Responses;
using Tersivanta.Api.Features.Reports.Requests;
using Tersivanta.Api.Features.Reports.Services;

namespace Tersivanta.Api.Features.Reports.Controllers;

[ApiController, Authorize(Roles = "registrar,admin"), Route("api/v1/reports")]
public sealed class ReportsController(ReportService service, ReportDatasetService datasets) : BaseApiController
{
    [HttpGet("filters")]
    public async Task<IActionResult> Filters(CancellationToken cancellationToken) => OkResponse(await datasets.FiltersAsync(User, cancellationToken));

    [HttpGet("datasets/{kind}")]
    public async Task<IActionResult> Dataset(string kind, [FromQuery] ReportDatasetQuery request, CancellationToken cancellationToken) =>
        OkResponse(await datasets.GetAsync(User, kind, request, false, cancellationToken));

    [HttpGet("datasets/{kind}/export")]
    public async Task<IActionResult> Export(string kind, [FromQuery] string format, [FromQuery] ReportDatasetQuery request, CancellationToken cancellationToken)
    {
        var report = await datasets.GetAsync(User, kind, request, true, cancellationToken);
        return format switch
        {
            "xlsx" => File(ExcelWorkbook.Create(report.Columns, report.Rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{kind}.xlsx"),
            "csv" => File(ReportDatasetService.ExportCsv(report), "text/csv; charset=utf-8", $"{kind}.csv"),
            _ => BadRequestResponse("Choose CSV or Excel."),
        };
    }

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
