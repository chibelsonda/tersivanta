using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Registrar.Requests;
using Tersivanta.Api.Features.Registrar.Responses;
using Tersivanta.Api.Features.Registrar.Services;

namespace Tersivanta.Api.Features.Registrar.Controllers;

[ApiController, Authorize(Roles = "registrar,admin,student"), Route("api/v1/registrar")]
public sealed class RegistrarController(RegistrarService service) : BaseApiController
{
    [HttpGet("document-requests")]
    [ProducesResponseType<ApiResponse<DocumentRequestOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DocumentRequests([FromQuery] string? status, CancellationToken cancellationToken) => OkResponse(await service.GetDocumentRequestsAsync(User, status, cancellationToken));

    [HttpPost("document-requests")]
    [ProducesResponseType<ApiResponse<DocumentRequestResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateDocumentRequest(CreateDocumentRequestRequest request, IValidator<CreateDocumentRequestRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreateDocumentRequestAsync(User, request, cancellationToken));
    }

    [HttpPost("document-requests/{publicId:guid}/issue"), Authorize(Roles = "registrar,admin")]
    [ProducesResponseType<ApiResponse<DocumentRequestResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> IssueDocumentRequest(Guid publicId, IssueDocumentRequest request, IValidator<IssueDocumentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.IssueDocumentRequestAsync(User, publicId, request, cancellationToken), "Document request issued.");
    }

    [HttpGet("document-requests/{publicId:guid}/download")]
    [ProducesResponseType<ApiResponse<DocumentDownloadResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DownloadDocument(Guid publicId, CancellationToken cancellationToken) => OkResponse(await service.DownloadDocumentAsync(User, publicId, cancellationToken));
}
