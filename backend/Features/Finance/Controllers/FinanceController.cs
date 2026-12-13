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
public sealed class FinanceController(FinanceService service, TuitionScheduleService tuitionSchedules, InstallmentService installments, CollectionService collections) : BaseApiController
{
    [HttpGet("overview")]
    [ProducesResponseType<ApiResponse<FinanceOverviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken) => OkResponse(await service.GetOverviewAsync(User, cancellationToken));

    [HttpGet("collections"), Authorize(Roles = "admin,accounting")]
    [ProducesResponseType<ApiResponse<DailyCollectionsResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DailyCollections([FromQuery] DailyCollectionsRequest request, IValidator<DailyCollectionsRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await collections.GetDailyReportAsync(User, request, cancellationToken));
    }

    [HttpGet("collections/reconciliations"), Authorize(Roles = "admin,accounting")]
    [ProducesResponseType<ApiResponse<PagedResponse<CollectionReconciliationResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReconciliationHistory([FromQuery] DailyCollectionsRequest request, IValidator<DailyCollectionsRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await collections.GetHistoryAsync(User, request, cancellationToken));
    }

    [HttpPost("collections/reconciliations"), Authorize(Roles = "admin,accounting")]
    [ProducesResponseType<ApiResponse<CollectionReconciliationResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> SaveReconciliation(SaveCollectionReconciliationRequest request,
        IValidator<SaveCollectionReconciliationRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await collections.SaveReconciliationAsync(User, request, cancellationToken), "Reconciliation recorded.");
    }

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

    [HttpPut("assessments/{publicId:guid}/installments"), Authorize(Roles = "admin,accounting")]
    public async Task<IActionResult> SetInstallments(Guid publicId, SetInstallmentsRequest request, IValidator<SetInstallmentsRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await installments.SetAsync(User, publicId, request, cancellationToken));
    }

    [HttpGet("tuition/programs")]
    public async Task<IActionResult> TuitionPrograms(CancellationToken cancellationToken) => OkResponse(await tuitionSchedules.ProgramsAsync(User, cancellationToken));

    [HttpGet("terms/{publicId:guid}/tuition")]
    public async Task<IActionResult> ListTuition(Guid publicId, CancellationToken cancellationToken) =>
        OkResponse(await tuitionSchedules.ListAsync(User, publicId, cancellationToken));

    [HttpPut("terms/{publicId:guid}/tuition"), Authorize(Roles = "admin,accounting")]
    public async Task<IActionResult> SetTuition(Guid publicId, SetTuitionFeeScheduleRequest request, IValidator<SetTuitionFeeScheduleRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await tuitionSchedules.SetAsync(User, publicId, request, cancellationToken));
    }

    [HttpPost("payments/{publicId:guid}/reverse"), Authorize(Roles = "admin,accounting")]
    public async Task<IActionResult> ReversePayment(Guid publicId, PaymentCorrectionRequest request, IValidator<PaymentCorrectionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.CorrectPaymentAsync(User, publicId, request, false, cancellationToken));
    }

    [HttpPost("payments/{publicId:guid}/refund"), Authorize(Roles = "admin,accounting")]
    public async Task<IActionResult> RefundPayment(Guid publicId, PaymentCorrectionRequest request, IValidator<PaymentCorrectionRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await service.CorrectPaymentAsync(User, publicId, request, true, cancellationToken));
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
