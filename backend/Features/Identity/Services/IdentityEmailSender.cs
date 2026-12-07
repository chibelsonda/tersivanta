using System.Net.Http.Headers;
using System.Net.Http.Json;
using Tersivanta.Api.Features.Identity.Entities;

namespace Tersivanta.Api.Features.Identity.Services;

public interface IIdentityEmailSender
{
    Task SendAsync(
        User user,
        string template,
        string token,
        DateTime expiresAtUtc,
        CancellationToken cancellationToken);
}

public sealed class IdentityEmailSender(
    HttpClient httpClient,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<IdentityEmailSender> logger) : IIdentityEmailSender
{
    public async Task SendAsync(
        User user,
        string template,
        string token,
        DateTime expiresAtUtc,
        CancellationToken cancellationToken)
    {
        var endpoint = configuration["TERSIVANTA_EMAIL_WEBHOOK_URL"];
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            if (environment.IsDevelopment())
            {
                logger.LogInformation(
                    "Identity email delivery is not configured for development; template {Template} was prepared for {Email}.",
                    template,
                    user.Email);
                return;
            }

            throw new InvalidOperationException("TERSIVANTA_EMAIL_WEBHOOK_URL must be configured outside development.");
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri)
            || endpointUri.Scheme is not ("http" or "https")
            || (!environment.IsDevelopment() && endpointUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("TERSIVANTA_EMAIL_WEBHOOK_URL must be an absolute HTTPS URL outside development.");
        }

        var webAppUrl = configuration["TERSIVANTA_WEB_APP_URL"];
        if (string.IsNullOrWhiteSpace(webAppUrl))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("TERSIVANTA_WEB_APP_URL must be configured outside development.");
            }

            webAppUrl = "http://localhost:5173";
        }

        if (!Uri.TryCreate(webAppUrl, UriKind.Absolute, out var webAppUri)
            || webAppUri.Scheme is not ("http" or "https")
            || (!environment.IsDevelopment() && webAppUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("TERSIVANTA_WEB_APP_URL must be an absolute HTTPS URL outside development.");
        }

        var route = template == "password-reset" ? "/auth/reset-password" : "/auth/verify-email";
        var actionUrl = $"{webAppUri.AbsoluteUri.TrimEnd('/')}{route}?token={Uri.EscapeDataString(token)}";
        var message = new IdentityEmailMessage(
            user.Email,
            user.DisplayName,
            template,
            actionUrl,
            expiresAtUtc);

        using var request = new HttpRequestMessage(HttpMethod.Post, endpointUri)
        {
            Content = JsonContent.Create(message),
        };
        var apiKey = configuration["TERSIVANTA_EMAIL_API_KEY"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }
        else if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("TERSIVANTA_EMAIL_API_KEY must be configured outside development.");
        }

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "Identity email provider returned HTTP status {StatusCode} for template {Template}.",
                (int)response.StatusCode,
                template);
            throw new InvalidOperationException("The configured identity email provider did not accept the message.");
        }
    }

    private sealed record IdentityEmailMessage(
        string Email,
        string DisplayName,
        string Template,
        string ActionUrl,
        DateTime ExpiresAtUtc);
}
