using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The API is consumed by browsers and other clients, so every response carries
/// the baseline security headers, and the JSON-only CSP is complete.
/// </summary>
public class SecurityHeadersTests : IClassFixture<EasyLearnApiFactory>
{
    private readonly EasyLearnApiFactory _factory;
    private readonly HttpClient _client;

    public SecurityHeadersTests(EasyLearnApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public async Task ApiResponse_CarriesBaselineSecurityHeaders()
    {
        using var response = await _client.GetAsync("/api/Courses");

        response.Headers.GetValues("X-Content-Type-Options")
            .Should().ContainSingle().Which.Should().Be("nosniff");
        response.Headers.GetValues("Referrer-Policy")
            .Should().ContainSingle().Which.Should().Be("strict-origin-when-cross-origin");
        response.Headers.GetValues("X-Frame-Options")
            .Should().ContainSingle().Which.Should().Be("DENY");
        response.Headers.GetValues("Content-Security-Policy")
            .Should().ContainSingle().Which.Should().Be("default-src 'none'; frame-ancestors 'none'");
    }

    [Fact]
    public async Task DevelopmentHost_OverHttpsNonLocalhost_DoesNotSendHsts()
    {
        // HSTS is production-only. Over HTTPS on a non-localhost host, a
        // Development-time UseHsts() would pin the browser for 30 days.
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://easylearn.test")
        });

        using var response = await client.GetAsync("/api/Courses");

        response.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
    }

    [Fact]
    public async Task ProductionHost_OverHttpsNonLocalhost_SendsHsts()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            // Production requires at least one allowed CORS origin.
            builder.UseSetting("Cors:AllowedOrigins:0", "https://ui.example");
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://easylearn.test")
        });

        using var response = await client.GetAsync("/api/Courses");

        response.Headers.GetValues("Strict-Transport-Security")
            .Should().ContainSingle().Which.Should().Contain("max-age=2592000");
    }

    [Fact]
    public async Task ErrorResponse_StillCarriesSecurityHeaders()
    {
        // The exception handler clears the response before writing ProblemDetails;
        // the headers must be registered so they survive that (OnStarting).
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Testing:EnableThrowEndpoint", "true"));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.GetAsync("/__test/throw");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        response.Headers.GetValues("X-Content-Type-Options")
            .Should().ContainSingle().Which.Should().Be("nosniff");
        response.Headers.GetValues("Content-Security-Policy")
            .Should().ContainSingle().Which.Should().Be("default-src 'none'; frame-ancestors 'none'");
    }

    [Fact]
    public async Task SwaggerUi_KeepsOtherHeaders_ButIsExemptFromStrictCsp()
    {
        using var response = await _client.GetAsync("/swagger/index.html");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("X-Content-Type-Options")
            .Should().ContainSingle().Which.Should().Be("nosniff");
        // Swagger UI ships its own CDN scripts/styles; the JSON CSP would break it.
        response.Headers.Contains("Content-Security-Policy").Should().BeFalse();
    }
}
