using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Students.Services;
using Tersivanta.Api.Features.Students.Responses;

namespace Tersivanta.Api.Features.Students.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,admission_officer,student_services"), Route("api/v1/students")]
public sealed class StudentsController(StudentService service) : BaseApiController
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<StudentListItemResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default) => OkResponse(await service.ListAsync(User, search, page, pageSize, cancellationToken));

    [HttpGet("{publicId:guid}")]
    [ProducesResponseType<ApiResponse<StudentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(User, publicId, cancellationToken);
        return result is null ? NotFoundResponse<object>("Student not found.") : OkResponse(result);
    }
}
