using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Tersivanta.Api.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Tersivanta.Api.Tests;

public sealed class ApiFactory(string? connectionString = null) : WebApplicationFactory<Program>
{
    private const string SigningKey = "test-signing-key-with-at-least-32-characters";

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
                ["TERSIVANTA_JWT_SIGNING_KEY"] = SigningKey,
                ["TERSIVANTA_ALLOWED_ORIGINS"] = "http://localhost",
            };

            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                testSettings["ConnectionStrings:Default"] = connectionString;
            }

            configuration.AddInMemoryCollection(testSettings);
        });
        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<JwtBearerOptions>("Bearer", options =>
                options.TokenValidationParameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)));
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            }
        });
    }
}
