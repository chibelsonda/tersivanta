using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Tersivanta.Api.Tests;

public sealed class ApiFactory(string? connectionString = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            configuration.AddJsonFile(
                Path.Combine(context.HostingEnvironment.ContentRootPath, "appsettings.Testing.json"),
                optional: true,
                reloadOnChange: false);

            var testSettings = new Dictionary<string, string?>
            {
                ["TERSIVANTA_JWT_SIGNING_KEY"] = "test-signing-key-with-at-least-32-characters",
                ["TERSIVANTA_ALLOWED_ORIGINS"] = "http://localhost",
            };

            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                testSettings["ConnectionStrings:Default"] = connectionString;
            }

            configuration.AddInMemoryCollection(testSettings);
        });
    }
}
