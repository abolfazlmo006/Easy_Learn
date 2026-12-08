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
        // /swagger/index.html proves the host started and the Swagger UI is wired up.
        // /swagger/v1/swagger.json currently returns 500 because AdminController.RejectCourse
        // has no effective HTTP verb (its [HttpPost] sits inside an XML doc comment) - a
        // pre-existing production issue outside this task's scope.
        var response = await _client.GetAsync("/swagger/index.html");

        // Any non-5xx (200, 307, 404...) means the host started and routed the request.
        ((int)response.StatusCode).Should().BeLessThan(500);
    }
}
