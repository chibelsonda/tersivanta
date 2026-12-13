using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Tersivanta.Api.Common.Exceptions;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class PayMongoClient(HttpClient client)
{
    public const string Provider = "paymongo-hosted";
    private const string PaidEvent = "checkout_session.payment.paid";
    private static readonly Uri Api = new("https://api.paymongo.com/");

    public async Task<PayMongoSession> CreateAsync(PayMongoCredentials credentials, Guid reference, decimal amount, string returnUrl,
        string[] paymentMethods, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Post, "v2/checkout_sessions", credentials);
        request.Headers.Add("Idempotency-Key", reference.ToString("N"));
        request.Content = JsonContent.Create(new
        {
            data = new
            {
                attributes = new
                {
                    line_items = new[] { new { name = "Student account payment", quantity = 1, currency = "PHP", amount = decimal.ToInt64(amount * 100m) } },
                    payment_method_types = paymentMethods,
                    success_url = returnUrl,
                    cancel_url = returnUrl,
                    reference_number = reference.ToString("N"),
                    pass_on_fees = false,
                }
            }
        });
        return (await SendAsync(request, cancellationToken, creating: true))!;
    }

    public async Task<PayMongoSession> RetrieveAsync(PayMongoCredentials credentials, string sessionId, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Get, $"v1/checkout_sessions/{Uri.EscapeDataString(sessionId)}", credentials);
        return (await SendAsync(request, cancellationToken))!;
    }

    public async Task<PayMongoSession> ExpireAsync(PayMongoCredentials credentials, string sessionId, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Post, $"v1/checkout_sessions/{Uri.EscapeDataString(sessionId)}/expire", credentials);
        return await SendAsync(request, cancellationToken, retrieveOnRefusal: true)
            ?? await RetrieveAsync(credentials, sessionId, cancellationToken);
    }

    public static PayMongoSession? VerifyWebhook(PayMongoCredentials credentials, string signatureHeader, byte[] body)
    {
        var fields = signatureHeader.Split(',', StringSplitOptions.TrimEntries)
            .Select(part => part.Split('=', 2, StringSplitOptions.TrimEntries)).ToArray();
        var timestampFields = fields.Where(parts => parts.Length == 2 && parts[0] == "t").Select(parts => parts[1]).ToArray();
        var expectedField = credentials.LiveMode ? "li" : "te";
        var signatureFields = fields.Where(parts => parts.Length == 2 && parts[0] == expectedField).Select(parts => parts[1]).ToArray();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (timestampFields.Length != 1 || signatureFields.Length != 1
            || !long.TryParse(timestampFields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp)
            || timestamp < now - 300 || timestamp > now + 300 || signatureFields[0].Length != 64)
            throw new UnauthorizedAccessException("Invalid PayMongo webhook signature.");
        byte[] supplied;
        try
        {
            supplied = Convert.FromHexString(signatureFields[0]);
        }
        catch (FormatException)
        {
            throw new UnauthorizedAccessException("Invalid PayMongo webhook signature.");
        }
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(credentials.WebhookSecret));
        hmac.AppendData(Encoding.UTF8.GetBytes(timestampFields[0] + "."));
        hmac.AppendData(body);
        if (!CryptographicOperations.FixedTimeEquals(hmac.GetHashAndReset(), supplied))
            throw new UnauthorizedAccessException("Invalid PayMongo webhook signature.");

        try
        {
            using var document = JsonDocument.Parse(body);
            var data = document.RootElement.GetProperty("data");
            var notification = data.TryGetProperty("attributes", out var attributes) ? attributes : data;
            if (notification.GetProperty("livemode").GetBoolean() != credentials.LiveMode)
                throw new UnauthorizedAccessException("The PayMongo webhook mode does not match.");
            if (notification.GetProperty("type").GetString() != PaidEvent) return null;
            var session = ReadSession(notification.GetProperty("data"));
            if (session.Payment is null) throw new JsonException();
            return session;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            throw new PayMongoProtocolException("The payment notification could not be read.", HttpStatusCode.BadRequest);
        }
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string path, PayMongoCredentials credentials)
    {
        var request = new HttpRequestMessage(method, new Uri(Api, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials.SecretKey + ":")));
        return request;
    }

    private async Task<PayMongoSession?> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken,
        bool retrieveOnRefusal = false, bool creating = false)
    {
        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            if (retrieveOnRefusal && response.StatusCode == HttpStatusCode.BadRequest) return null;
            if (creating && response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity
                && await IsValidationRejectionAsync(response, cancellationToken))
                throw new PayMongoCheckoutRejectedException();
            if (!response.IsSuccessStatusCode)
                throw new PayMongoProtocolException("PayMongo did not accept the request. Check the provider account or retry the same checkout.", HttpStatusCode.BadGateway);
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            return ReadSession(document.RootElement.GetProperty("data"));
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new PayMongoProtocolException("PayMongo did not return a usable response. Retry the same checkout.", HttpStatusCode.BadGateway);
        }
    }

    private static async Task<bool> IsValidationRejectionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        return document.RootElement.TryGetProperty("errors", out var errors)
            && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0
            && errors.EnumerateArray().All(error => error.TryGetProperty("code", out var code)
                && code.GetString() is "parameter_invalid" or "parameter_required" or "parameter_below_minimum" or "parameter_above_maximum");
    }

    private static PayMongoSession ReadSession(JsonElement resource)
    {
        if (resource.GetProperty("type").GetString() != "checkout_session") throw new JsonException();
        var sessionId = ReadProviderId(resource, "cs_");
        var attributes = resource.GetProperty("attributes");
        if (!Guid.TryParseExact(attributes.GetProperty("reference_number").GetString(), "N", out var reference)) throw new JsonException();
        string? hostedUrl = null;
        if (attributes.TryGetProperty("checkout_url", out var url) && url.ValueKind == JsonValueKind.String)
        {
            if (!Uri.TryCreate(url.GetString(), UriKind.Absolute, out var target) || target.Scheme != Uri.UriSchemeHttps
                || target.IdnHost != "checkout.paymongo.com" || !target.IsDefaultPort || target.UserInfo.Length != 0)
                throw new JsonException();
            hostedUrl = target.AbsoluteUri;
        }

        PayMongoPayment? paid = null;
        if (attributes.TryGetProperty("payments", out var payments) && payments.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in payments.EnumerateArray())
            {
                var payment = entry.GetProperty("attributes");
                if (payment.GetProperty("status").GetString() != "paid") continue;
                if (paid != null || payment.GetProperty("currency").GetString() != "PHP") throw new JsonException();
                var amount = payment.GetProperty("amount").GetInt64();
                paid = new(ReadProviderId(entry, "pay_"), amount / 100m);
            }
        }
        var status = attributes.TryGetProperty("status", out var value) ? value.GetString() : null;
        return new(sessionId, reference, hostedUrl, status == "expired", paid);
    }

    private static string ReadProviderId(JsonElement resource, string prefix)
    {
        var id = resource.GetProperty("id").GetString();
        if (id is null || id.Length > 120 || !id.StartsWith(prefix, StringComparison.Ordinal) || id.Length <= prefix.Length
            || id.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_'))
            throw new JsonException();
        return id;
    }
}

public sealed record PayMongoSession(string SessionId, Guid Reference, string? CheckoutUrl, bool Expired, PayMongoPayment? Payment);
public sealed record PayMongoPayment(string PaymentId, decimal Amount);
public sealed class PayMongoProtocolException(string message, HttpStatusCode statusCode) : AppException(message, statusCode);
public sealed class PayMongoCheckoutRejectedException()
    : AppException("PayMongo rejected the checkout amount or configuration. Review the payment details and try again.", HttpStatusCode.UnprocessableEntity);
