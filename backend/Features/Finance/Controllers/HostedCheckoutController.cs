using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Services;

namespace Tersivanta.Api.Features.Finance.Controllers;

[ApiController, Authorize(Roles = "student,admin,registrar,accounting"), Route("api/v1/finance/checkout-sessions")]
public sealed class HostedCheckoutController(HostedCheckoutService checkout) : BaseApiController
{
    private const int MaxWebhookBytes = 256 * 1024;

    [HttpGet("availability")]
    public async Task<IActionResult> Availability(CancellationToken cancellationToken) =>
        OkResponse(await checkout.GetAvailabilityAsync(User, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Account([FromQuery] CheckoutAccountRequest request, IValidator<CheckoutAccountRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await checkout.GetAccountAsync(User, request, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Begin(BeginCheckoutRequest request, IValidator<BeginCheckoutRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await checkout.BeginAsync(User, request, cancellationToken), "Checkout opened.");
    }

    [HttpPost("{publicId:guid}/refresh")]
    public async Task<IActionResult> Refresh(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await checkout.CheckAsync(User, publicId, false, cancellationToken));

    [HttpPost("{publicId:guid}/expire")]
    public async Task<IActionResult> Expire(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await checkout.CheckAsync(User, publicId, true, cancellationToken));

    [Authorize(Roles = "admin,accounting"), HttpPost("{publicId:guid}/recover")]
    public async Task<IActionResult> Recover(Guid publicId, RecoverCheckoutRequest request, IValidator<RecoverCheckoutRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await checkout.RecoverAsync(User, publicId, request.SessionId, cancellationToken));
    }

    [AllowAnonymous, HttpPost("~/api/v1/finance/payment-webhooks/paymongo/{institutionPublicId:guid}")]
    public async Task<IActionResult> Webhook(Guid institutionPublicId, CancellationToken cancellationToken)
    {
        var signature = Request.Headers["Paymongo-Signature"].ToString();
        if (signature.Length is 0 or > 1024) throw new UnauthorizedAccessException("Invalid PayMongo webhook signature.");
        if (Request.ContentLength > MaxWebhookBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge, ApiResponse.Fail("Payment notification is too large."));
        var buffer = new byte[MaxWebhookBytes + 1];
        var count = await Request.Body.ReadAtLeastAsync(buffer.AsMemory(), buffer.Length, false, cancellationToken);
        if (count > MaxWebhookBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge, ApiResponse.Fail("Payment notification is too large."));
        await checkout.ReceiveWebhookAsync(institutionPublicId, signature, buffer[..count], cancellationToken);
        return OkResponse(true);
    }
}
