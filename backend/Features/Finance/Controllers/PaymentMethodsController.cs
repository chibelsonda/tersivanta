using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Services;

namespace Tersivanta.Api.Features.Finance.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,accounting"), Route("api/v1/finance/payment-methods")]
public sealed class PaymentMethodsController(PaymentMethodService service) : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        OkResponse(await service.ListAsync(User, false, cancellationToken));

    [HttpGet("configuration"), Authorize(Policy = WorkflowPermissions.Manage)]
    public async Task<IActionResult> Configuration(CancellationToken cancellationToken) =>
        OkResponse(await service.ListAsync(User, true, cancellationToken));

    [HttpPut, Authorize(Policy = WorkflowPermissions.Manage)]
    public async Task<IActionResult> Save(SavePaymentMethodRequest request, IValidator<SavePaymentMethodRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.SaveAsync(User, request, cancellationToken), "Payment method saved.");
    }
}
