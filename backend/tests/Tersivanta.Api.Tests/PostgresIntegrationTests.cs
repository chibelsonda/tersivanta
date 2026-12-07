using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tersivanta.Api.Data;
using Tersivanta.Api.Data.Seeding;

namespace Tersivanta.Api.Tests;

public sealed class PostgresIntegrationTests
{
    [PostgresFact]
    public async Task Dedicated_postgres_database_applies_migrations_and_seeds_demo_data()
    {
        var connectionString = Environment.GetEnvironmentVariable("TERSIVANTA_TEST_CONNECTION_STRING");

        await using var factory = new ApiFactory(connectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();
        await DemoSeeder.SeedAsync(db);

        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.True(await db.Users.AnyAsync(user => user.Email == "registrar@northbridge.edu.ph"));
        Assert.True(await db.Institutions.AnyAsync(institution => institution.Name == "Northbridge University"));
    }
}

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        var environmentConnectionString = Environment.GetEnvironmentVariable("TERSIVANTA_TEST_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(environmentConnectionString) && !HasTestingSettingsFile())
        {
            Skip = "Configure backend/appsettings.Testing.json or set TERSIVANTA_TEST_CONNECTION_STRING to a dedicated PostgreSQL test database.";
        }
    }

    private static bool HasTestingSettingsFile()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "appsettings.Testing.json")) ||
                File.Exists(Path.Combine(directory.FullName, "backend", "appsettings.Testing.json")))
            {
                return true;
            }
        }

        return false;
    }
}
