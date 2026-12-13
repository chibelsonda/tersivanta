namespace Tersivanta.Api.Features.Finance.Responses;

public sealed record HostedCheckoutResponse(Guid PublicId, decimal Amount, string Currency, string Status, bool LiveMode,
    string? CheckoutUrl, DateTime? CompletedAtUtc, string? FailureReason);

public sealed record CheckoutAvailabilityResponse(bool Available, bool LiveMode);

public sealed record CheckoutAccountResponse(decimal Balance, HostedCheckoutResponse? Checkout);
