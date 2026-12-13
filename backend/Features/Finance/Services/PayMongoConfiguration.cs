using System.Security.Cryptography;
using System.Text;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class PayMongoConfiguration(IConfiguration configuration, IHostEnvironment environment)
{
    public PayMongoCredentials? ForInstitution(Guid institutionPublicId)
    {
        var section = configuration.GetSection($"PayMongo:Institutions:{institutionPublicId:D}");
        var secret = section["SecretKey"]?.Trim();
        var webhookSecret = section["WebhookSecret"]?.Trim();
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(webhookSecret)) return null;

        var sandbox = environment.IsDevelopment() || environment.IsEnvironment("Testing");
        var live = !sandbox && section.GetValue<bool>("EnableLivePayments") && secret.StartsWith("sk_live_", StringComparison.Ordinal);
        if (!live && (!sandbox || !secret.StartsWith("sk_test_", StringComparison.Ordinal))) return null;

        var methods = (section["PaymentMethodTypes"] ?? "qrph")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToArray();
        if (methods.Length == 0 || methods.Any(method => method.Length > 40
            || method.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_')))
            return null;

        return new(secret, webhookSecret, live, methods);
    }

    public Uri? ReturnPage(bool student)
    {
        if (!Uri.TryCreate(configuration["TERSIVANTA_WEB_APP_URL"], UriKind.Absolute, out var origin)
            || origin.UserInfo.Length != 0 || origin.Query.Length != 0 || origin.Fragment.Length != 0
            || (origin.Scheme != Uri.UriSchemeHttps && !(environment.IsDevelopment() && origin.IsLoopback && origin.Scheme == Uri.UriSchemeHttp)))
            return null;
        return new Uri(origin.AbsoluteUri.TrimEnd('/') + (student ? "/app/portal" : "/app/finance"));
    }
}

public sealed class PayMongoCredentials(string secretKey, string webhookSecret, bool liveMode, string[] methods)
{
    public string SecretKey { get; } = secretKey;
    public string WebhookSecret { get; } = webhookSecret;
    public bool LiveMode { get; } = liveMode;
    public string[] Methods { get; } = methods;
    public string KeyFingerprint { get; } = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secretKey)));
}
