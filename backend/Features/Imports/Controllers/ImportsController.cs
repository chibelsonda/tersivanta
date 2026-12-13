using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Imports.Services;

namespace Tersivanta.Api.Features.Imports.Controllers;

[ApiController, Authorize(Roles = "admin"), Route("api/v1/imports")]
public sealed class ImportsController(InstitutionImportService service) : BaseApiController
{
    [HttpGet("templates")]
    public IActionResult Templates() => OkResponse(InstitutionImportService.Templates);

    [HttpGet("history")]
    public async Task<IActionResult> History(CancellationToken cancellationToken) => OkResponse(await service.HistoryAsync(User, cancellationToken));

    [HttpPost("{dataset}/preview"), RequestSizeLimit(ImportFileReader.MaximumBytes + 65536)]
    public async Task<IActionResult> Preview(string dataset, IFormFile file, CancellationToken cancellationToken) =>
        OkResponse(await service.RunAsync(User, dataset, file, false, cancellationToken));

    [HttpPost("{dataset}/commit"), RequestSizeLimit(ImportFileReader.MaximumBytes + 65536)]
    public async Task<IActionResult> Commit(string dataset, IFormFile file, CancellationToken cancellationToken) =>
        OkResponse(await service.RunAsync(User, dataset, file, true, cancellationToken));
}
