using Microsoft.AspNetCore.Mvc.Testing;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// Every UI response (pages, static files, hubs) must carry the baseline
/// security headers, and the CSP must allow the CDN hosts the views load.
/// </summary>
public sealed class SecurityHeadersTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public SecurityHeadersTests(WebApplicationFactory<Program> factory) =>
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

    [Fact]
    public async Task UiResponse_CarriesBaselineSecurityHeaders()
    {
        using var response = await _client.GetAsync("/sitemap.xml");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());

        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        // SignalR negotiate (same-origin) plus the WebSocket transports.
        Assert.Contains("connect-src 'self' ws: wss:", csp);
    }

    // The allowlist mirrors what `rg -o 'https://[a-z0-9.-]+' Easy_Learn.UI --glob '*.cshtml'`
    // finds for resources the views actually load.
    [Theory]
    [InlineData("https://cdn.jsdelivr.net")]
    [InlineData("https://cdnjs.cloudflare.com")]
    [InlineData("https://cdn.ckeditor.com")]
    public async Task Csp_AllowsEveryCdnHostTheViewsLoad(string host)
    {
        using var response = await _client.GetAsync("/sitemap.xml");

        var csp = response.Headers.GetValues("Content-Security-Policy").Single();

        Assert.Contains(host, csp);
    }

    [Fact]
    public async Task Csp_DoesNotAllowEval()
    {
        using var response = await _client.GetAsync("/sitemap.xml");

        var csp = response.Headers.GetValues("Content-Security-Policy").Single();

        Assert.DoesNotContain("'unsafe-eval'", csp);
    }
}
