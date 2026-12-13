using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Students.Requests;
using Tersivanta.Api.Features.Students.Services;
using Tersivanta.Api.Features.Students.Responses;

namespace Tersivanta.Api.Features.Students.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,admission_officer,student_services"), Route("api/v1/students")]
public sealed class StudentsController(StudentService service, StudentAcademicHistoryService academicHistory) : BaseApiController
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<StudentListItemResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] StudentDirectoryQuery filters, CancellationToken cancellationToken) =>
        OkResponse(await service.ListAsync(User, filters, cancellationToken));

    [HttpGet("options")]
    public async Task<IActionResult> Options(CancellationToken cancellationToken) => OkResponse(await service.GetOptionsAsync(User, cancellationToken));

    [HttpGet("export.csv"), Authorize(Roles = "admin,registrar")]
    public async Task<IActionResult> Export([FromQuery] StudentDirectoryQuery filters, CancellationToken cancellationToken) =>
        File(await service.ExportAsync(User, filters, cancellationToken), "text/csv; charset=utf-8", "student-directory.csv");

    [HttpPost, Authorize(Roles = "admin,registrar")]
    public async Task<IActionResult> Create(CreateStudentRequest request, IValidator<CreateStudentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(new CreatedStudentResponse(await service.CreateAsync(User, request, cancellationToken)));
    }

    [HttpGet("{publicId:guid}/academic-history"), Authorize(Roles = "admin,registrar")]
    public async Task<IActionResult> AcademicHistory(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await academicHistory.GetAsync(User, publicId, cancellationToken));

    [HttpPost("{publicId:guid}/transfer"), Authorize(Roles = "admin,registrar")]
    public async Task<IActionResult> Transfer(Guid publicId, TransferStudentRequest request, IValidator<TransferStudentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        await academicHistory.TransferAsync(User, publicId, request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{publicId:guid}/credits"), Authorize(Roles = "admin,registrar")]
    public async Task<IActionResult> Credit(Guid publicId, CreditStudentSubjectRequest request, IValidator<CreditStudentSubjectRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await academicHistory.CreditAsync(User, publicId, request, cancellationToken));
    }

    [HttpGet("{publicId:guid}")]
    [ProducesResponseType<ApiResponse<StudentResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(User, publicId, cancellationToken);
        return result is null ? NotFoundResponse<object>("Student not found.") : OkResponse(result);
    }
}
