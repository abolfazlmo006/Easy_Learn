using Easy_Learn.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Test host factory that replaces the startup data seeder with a no-op.
/// Integration tests have no database, and this also keeps them deterministic:
/// they never read a developer's user-secrets or touch a real SQL Server.
/// </summary>
public sealed class EasyLearnApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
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
