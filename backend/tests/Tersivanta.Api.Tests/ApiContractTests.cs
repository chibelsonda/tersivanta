using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tersivanta.Api.Tests;

public sealed class ApiContractTests
{
    [Fact]
    public async Task Health_endpoint_returns_healthy()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Protected_dashboard_returns_shared_unauthorized_response()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/dashboard");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(root.GetProperty("success").GetBoolean());
        Assert.Equal("Authentication is required.", root.GetProperty("message").GetString());
        Assert.Equal("AUTHENTICATION_REQUIRED", root.GetProperty("errors").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Invalid_login_returns_validation_envelope()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = "not-an-email", Password = "short" });
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.False(root.GetProperty("success").GetBoolean());
        Assert.Equal("The request payload is invalid.", root.GetProperty("message").GetString());
        Assert.True(root.GetProperty("errors").TryGetProperty("email", out _));
        Assert.True(root.GetProperty("errors").TryGetProperty("password", out _));
    }
}
