using Easy_Learn.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Test host factory that replaces the startup data seeder with a no-op and
/// supplies fake configuration. Integration tests have no database or SMTP
/// account, and this keeps them deterministic: they never read a developer's
/// user-secrets, secrets, or touch real infrastructure.
/// </summary>
public sealed class EasyLearnApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // In-memory values are added last, so they win over appsettings and any
        // developer user-secrets: tests stay deterministic on every machine.
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Server=localhost;Database=Easy_Learn_Tests;Trusted_Connection=True;TrustServerCertificate=True;",
                ["JWT:Secret"] = "integration-test-only-signing-key-0123456789abcdef",
                ["JWT:ValidIssuer"] = "https://localhost:7297",
                ["JWT:ValidAudience"] = "https://localhost:7297",
                ["EmailSetting:Host"] = "localhost",
                ["EmailSetting:Port"] = "587",
                ["EmailSetting:Email"] = "tests@example.com",
                ["EmailSetting:Email_Complete"] = "tests@example.com",
                ["EmailSetting:Password"] = "test-only-password",
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDataSeeder>();
            services.AddScoped<IDataSeeder, NoOpDataSeeder>();
        });
    }

    private sealed class NoOpDataSeeder : IDataSeeder
    {
        public Task SeedAsync(string environmentName, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
