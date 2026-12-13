using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Academic.Services;
using Tersivanta.Api.Features.Academic.Requests;
using Tersivanta.Api.Features.Academic.Responses;
using Tersivanta.Api.Common.Validation;
using FluentValidation;

namespace Tersivanta.Api.Features.Academic.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,scheduler,faculty"), Route("api/v1/academics/catalog")]
public sealed class AcademicCatalogController(AcademicCatalogService service) : BaseApiController
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<AcademicCatalogResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) => OkResponse(await service.GetAsync(User, cancellationToken));

    [Authorize(Roles = "admin,registrar"), HttpPost("curriculum/versions")]
    public async Task<IActionResult> CreateVersion(CreateCurriculumVersionRequest request, IValidator<CreateCurriculumVersionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateVersionAsync(User, request, cancellationToken));
    }

    [Authorize(Roles = "admin,registrar"), HttpPost("curriculum/versions/{publicId:guid}/publish")]
    public async Task<IActionResult> PublishVersion(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await service.PublishVersionAsync(User, publicId, cancellationToken));

    [Authorize(Roles = "admin,registrar"), HttpPost("curriculum")]
    [ProducesResponseType<ApiResponse<AcademicCatalogResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddCurriculumCourse(AddCurriculumCourseRequest request, IValidator<AddCurriculumCourseRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.AddCurriculumCourseAsync(User, request, cancellationToken), "Curriculum course added.");
    }

    [Authorize(Roles = "admin,registrar"), HttpDelete("curriculum/{publicId:guid}")]
    [ProducesResponseType<ApiResponse<AcademicCatalogResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveCurriculumCourse(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.RemoveCurriculumCourseAsync(User, publicId, cancellationToken), "Curriculum course removed.");

    [Authorize(Roles = "admin,registrar"), HttpPost("prerequisites")]
    [ProducesResponseType<ApiResponse<AcademicCatalogResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddPrerequisite(AddSubjectPrerequisiteRequest request, IValidator<AddSubjectPrerequisiteRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.AddPrerequisiteAsync(User, request, cancellationToken), "Prerequisite added.");
    }

    [Authorize(Roles = "admin,registrar"), HttpDelete("prerequisites/{publicId:guid}")]
    [ProducesResponseType<ApiResponse<AcademicCatalogResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemovePrerequisite(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.RemovePrerequisiteAsync(User, publicId, cancellationToken), "Prerequisite removed.");
}
