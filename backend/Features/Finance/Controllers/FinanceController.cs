using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Validation;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Responses;
using Tersivanta.Api.Features.Finance.Services;

namespace Tersivanta.Api.Features.Finance.Controllers;

[ApiController, Authorize(Roles = "admin,registrar,accounting"), Route("api/v1/finance")]
public sealed class FinanceController(FinanceService service) : BaseApiController
{
    [HttpGet("overview")]
    [ProducesResponseType<ApiResponse<FinanceOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, cancellationToken));

    [HttpGet("students/{studentPublicId:guid}/accounts/{termPublicId:guid}")]
    [ProducesResponseType<ApiResponse<FinanceAccountDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Account(Guid studentPublicId, Guid termPublicId, CancellationToken cancellationToken) => OkResponse(await service.GetAccountAsync(User, studentPublicId, termPublicId, cancellationToken));

    [HttpPost("assessments")]
    [ProducesResponseType<ApiResponse<FinanceAccountDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GenerateAssessment(GenerateAssessmentRequest request, IValidator<GenerateAssessmentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.GenerateAssessmentAsync(User, request, cancellationToken), "Assessment generated.");
    }

    [HttpPost("payments")]
    [ProducesResponseType<ApiResponse<FinanceAccountDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PostPayment(PostPaymentRequest request, IValidator<PostPaymentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.PostPaymentAsync(User, request, cancellationToken), "Payment posted.");
    }

    [Authorize(Roles = "registrar,admin,accounting")]
    [HttpPost("payment-intents")]
    [ProducesResponseType<ApiResponse<FinanceAccountDetailResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePaymentIntent(CreatePaymentIntentRequest request, IValidator<CreatePaymentIntentRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await service.CreatePaymentIntentAsync(User, request, cancellationToken), "Payment intent created.");
    }

    [AllowAnonymous]
    [HttpPost("payment-webhooks/{provider}")]
    [ProducesResponseType<ApiResponse<FinanceAccountDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PaymentWebhook(string provider, PaymentWebhookRequest request, IValidator<PaymentWebhookRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var webhookKey = Request.Headers["X-Tersivanta-Webhook-Key"].FirstOrDefault() ?? "";
        return OkResponse(await service.ReconcilePaymentWebhookAsync(provider, request, webhookKey, cancellationToken), "Payment webhook reconciled.");
    }
}
