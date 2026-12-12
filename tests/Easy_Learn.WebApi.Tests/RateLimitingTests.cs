using System.Net;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.UserDto;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Rate limiting over the real HTTP pipeline. Each test builds its own host with
/// small limits, because the limiter state is in-memory per host: a shared fixture
/// would leak consumed permits between tests. The production defaults are not
/// weakened - only these hosts override them.
/// </summary>
public class RateLimitingTests
{
    [Fact]
    public async Task Login_UnderTheAuthLimit_IsNotRejected()
    {
        using var baseFactory = new EasyLearnApiFactory();
        using var factory = Configure(baseFactory, ("RateLimiting:Auth:PermitLimit", "2"));
        using var client = CreateClient(factory);

        var response = await Login(client);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_OverTheAuthLimit_Returns429WithPersianMessage()
    {
        using var baseFactory = new EasyLearnApiFactory();
        using var factory = Configure(baseFactory, ("RateLimiting:Auth:PermitLimit", "2"));
        using var client = CreateClient(factory);

        // The first two requests are within the fixed window.
        (await Login(client)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Login(client)).StatusCode.Should().Be(HttpStatusCode.OK);

        var rejected = await Login(client);

        rejected.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        var body = await rejected.Content.ReadFromJsonAsync<RateLimitBody>();
        body.Should().NotBeNull();
        body!.StatusCode.Should().Be(429);
        body.Message.Should().Contain("درخواست");
    }

    [Fact]
    public async Task NonAuthEndpoint_UsesTheGeneralTokenBucket()
    {
        using var baseFactory = new EasyLearnApiFactory();
        using var factory = Configure(
            baseFactory,
            ("RateLimiting:General:TokenLimit", "1"),
            ("RateLimiting:General:TokensPerPeriod", "1"),
            ("RateLimiting:General:ReplenishmentSeconds", "60"),
            ("Testing:EnableThrowEndpoint", "true"));
        using var client = CreateClient(factory);

        // The test endpoint throws on purpose, which is fine: the point is that the
        // request reached the endpoint (not a 429) and consumed the only token.
        (await client.GetAsync("/__test/throw")).StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        (await client.GetAsync("/__test/throw")).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    private static WebApplicationFactory<Program> Configure(
        EasyLearnApiFactory baseFactory,
        params (string Key, string Value)[] settings)
    {
        var userService = new Mock<IUserService>();
        userService.Setup(s => s.Login(It.IsAny<LoginDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoginResponse
            {
                SuccessFul = true,
                Message = "ok",
                FullName = "Test User",
                RefreshToken = "refresh-token"
            });

        return baseFactory.WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureTestServices(services =>
            {
                // The endpoint itself is not under test: keep the request away from
                // the database so only the limiter decides the outcome.
                services.RemoveAll<IUserService>();
                services.AddSingleton(userService.Object);
            });
        });
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

    private static Task<HttpResponseMessage> Login(HttpClient client) =>
        client.PostAsJsonAsync(
            "/api/Authentication/Login",
            new { UserName = "test-user", Password = "test-password" });

    private sealed record RateLimitBody(int StatusCode, string Message);
}
