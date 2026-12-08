using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Easy_Learn.WebApi.Tests;

public class WebApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public WebApiSmokeTests(WebApplicationFactory<Program> factory)
    {
        // The API pipeline calls UseHttpsRedirection, so target https to avoid a redirect.
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public async Task AppStarts()
    {
        // The Swagger document must be generated: proves the host started and every
        // controller action is unambiguous for Swagger/OpenAPI.
        var response = await _client.GetAsync("/swagger/v1/swagger.json");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }
}
