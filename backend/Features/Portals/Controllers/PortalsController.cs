using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Admissions.Services;
using Tersivanta.Api.Features.Identity.Requests;
using Tersivanta.Api.Features.Identity.Services;
using Tersivanta.Api.Features.Portals.Requests;
using Tersivanta.Api.Features.Portals.Services;

namespace Tersivanta.Api.Features.Portals.Controllers;

[ApiController, Authorize, Route("api/v1/portals")]
public sealed class PortalsController(PortalService service, AdmissionService admissions, AuthService auth) : BaseApiController
{
    [HttpGet("student"), Authorize(Roles = "student")]
    public async Task<IActionResult> Student(CancellationToken cancellationToken) =>
        OkResponse(await service.GetStudentAsync(User, cancellationToken));

    [HttpGet("applicant"), Authorize(Roles = "applicant")]
    public async Task<IActionResult> Applicant(CancellationToken cancellationToken) =>
        OkResponse(await service.GetApplicantAsync(User, cancellationToken));

    [HttpPost("applicant/applications"), Authorize(Roles = "applicant")]
    public async Task<IActionResult> Submit(SubmitApplicationRequest request, IValidator<SubmitApplicationRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(new { PublicId = await service.SubmitApplicationAsync(User, request, cancellationToken) });
    }

    [HttpGet("applicant/applications/{publicId:guid}"), Authorize(Roles = "applicant")]
    public async Task<IActionResult> Application(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await admissions.GetApplicantApplicationAsync(User, publicId, cancellationToken));

    [HttpPost("applicant/applications/{publicId:guid}/activate-student"), Authorize(Roles = "applicant")]
    public async Task<IActionResult> ActivateStudent(Guid publicId, ActivateStudentAccountRequest request,
        IValidator<ActivateStudentAccountRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await auth.ActivateStudentAsync(User, publicId, request, cancellationToken));
    }

    [HttpPost("applicant/applications/{publicId:guid}/files"), RequestSizeLimit(AdmissionService.MaxDocumentBytes + 65536), Authorize(Roles = "applicant")]
    public async Task<IActionResult> Upload(Guid publicId, [FromForm] string documentType, IFormFile file, CancellationToken cancellationToken) =>
        CreatedResponse(await admissions.UploadDocumentAsync(User, publicId, documentType, file, cancellationToken));

    [HttpGet("applicant/applications/{publicId:guid}/files/{filePublicId:guid}"), Authorize(Roles = "applicant")]
    public async Task<IActionResult> Download(Guid publicId, Guid filePublicId, CancellationToken cancellationToken)
    {
        var document = await admissions.DownloadDocumentAsync(User, publicId, filePublicId, cancellationToken);
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(document.Content, document.ContentType, document.FileName);
    }
}
