using Easy_learn.WebApi;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using System.Net;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The API is called from the UI's browser origin, so CORS must echo only the
/// allowed origins and advertise only the methods/headers the UI uses.
/// </summary>
public class CorsTests : IClassFixture<EasyLearnApiFactory>
{
    // The Development fallback in Program.cs, taken from the UI's launchSettings.json.
    private const string AllowedOrigin = "https://localhost:7224";
    private const string DisallowedOrigin = "https://evil.example.test";

    private readonly EasyLearnApiFactory _factory;
    private readonly HttpClient _client;

    public CorsTests(EasyLearnApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public async Task AllowedOrigin_ReceivesItsOwnOriginInAllowOrigin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Courses");
        request.Headers.Add("Origin", AllowedOrigin);

        var response = await _client.SendAsync(request);

        response.Headers.GetValues("Access-Control-Allow-Origin")
            .Should().ContainSingle().Which.Should().Be(AllowedOrigin);
    }

    [Fact]
    public async Task DisallowedOrigin_ReceivesNoAllowOrigin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/Courses");
        request.Headers.Add("Origin", DisallowedOrigin);

        var response = await _client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task Preflight_ForAllowedOrigin_AllowsUiMethodsAndHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/Courses");
        request.Headers.Add("Origin", AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin")
            .Should().ContainSingle().Which.Should().Be(AllowedOrigin);

        var allowedMethods = string.Join(",", response.Headers.GetValues("Access-Control-Allow-Methods"));
        allowedMethods.Should().Contain("POST").And.Contain("OPTIONS");

        var allowedHeaders = string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers"));
        allowedHeaders.Should().ContainEquivalentOf("Authorization")
            .And.ContainEquivalentOf("Content-Type");
    }

    [Fact]
    public async Task ConfiguredOrigin_IsTheOnlyAllowedOrigin()
    {
        // Proves the value really comes from Cors:AllowedOrigins: a wrong section
        // name or broken array binding would leave only the Development fallback.
        const string ConfiguredOrigin = "https://configured.example";
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Cors:AllowedOrigins:0", ConfiguredOrigin));

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var allowedRequest = new HttpRequestMessage(HttpMethod.Get, "/api/Courses");
        allowedRequest.Headers.Add("Origin", ConfiguredOrigin);
        var allowedResponse = await client.SendAsync(allowedRequest);
        allowedResponse.Headers.GetValues("Access-Control-Allow-Origin")
            .Should().ContainSingle().Which.Should().Be(ConfiguredOrigin);

        // The Development fallback is not configured in this host, so it must not
        // be allowed even though the base test host runs in Development.
        using var fallbackRequest = new HttpRequestMessage(HttpMethod.Get, "/api/Courses");
        fallbackRequest.Headers.Add("Origin", AllowedOrigin);
        var fallbackResponse = await client.SendAsync(fallbackRequest);
        fallbackResponse.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public void ProductionWithoutOrigins_FailsStartupValidation()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=test;",
                ["JWT:Secret"] = "test-signing-key-0123456789abcdef0123456789",
                ["JWT:ValidIssuer"] = "https://localhost:7297",
                ["JWT:ValidAudience"] = "https://localhost:7297",
            })
            .Build();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns("Production");

        var act = () => StartupConfigurationValidator.Validate(configuration, environment.Object);

        act.Should().Throw<InvalidOperationException>().WithMessage("*Cors:AllowedOrigins*");
    }
}
