using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Features.Finance.Services;

namespace Tersivanta.Api.Features.Finance.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,accounting,student"), Route("api/v1/payment-receipts")]
public sealed class PaymentReceiptsController(InstallmentService service) : BaseApiController
{
    [HttpGet("{publicId:guid}")]
    public async Task<IActionResult> Receipt(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await service.ReceiptAsync(User, publicId, cancellationToken));
}
