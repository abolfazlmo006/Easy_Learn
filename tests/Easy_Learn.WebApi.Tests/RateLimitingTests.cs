using System.Net;
using System.Net.Http.Json;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_learn.WebApi.RateLimiting;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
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
    // TestServer has no real socket, so tests set the client address through a
    // header that RemoteIpStartupFilter copies onto the connection feature.
    private const string RemoteIpHeader = "X-Test-Remote-IP";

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
    public async Task AuthLimit_IsPerClientIp()
    {
        using var baseFactory = new EasyLearnApiFactory();
        using var factory = Configure(baseFactory, ("RateLimiting:Auth:PermitLimit", "1"));
        using var client = CreateClient(factory);

        (await Login(client, "203.0.113.10")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Login(client, "203.0.113.10")).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);

        // A different address is a different partition: its budget is untouched.
        (await Login(client, "203.0.113.11")).StatusCode.Should().Be(HttpStatusCode.OK);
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

    [Theory]
    [InlineData("2001:db8:1:2:aaaa:bbbb:cccc:dddd", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:2:ffff:ffff:ffff:ffff", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::")]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    public void NormalizeAddress_KeepsOnePartitionPerIpv6Slash64(string input, string expected)
    {
        RateLimitingExtensions.NormalizeAddress(IPAddress.Parse(input)).Should().Be(expected);
    }

    [Fact]
    public void NormalizeAddress_WithoutAnAddress_UsesTheUnknownPartition()
    {
        RateLimitingExtensions.NormalizeAddress(null).Should().Be("unknown");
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
                services.AddSingleton<IStartupFilter, RemoteIpStartupFilter>();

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

    private static Task<HttpResponseMessage> Login(HttpClient client, string? remoteIp = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/Authentication/Login")
        {
            Content = JsonContent.Create(new { UserName = "test-user", Password = "test-password" })
        };

        if (remoteIp is not null)
        {
            request.Headers.Add(RemoteIpHeader, remoteIp);
        }

        return client.SendAsync(request);
    }

    /// <summary>
    /// Runs before the whole API pipeline and copies the test header onto the
    /// connection feature, so each request can pretend to come from another IP.
    /// </summary>
    private sealed class RemoteIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(RemoteIpHeader, out var raw)
                    && IPAddress.TryParse(raw.ToString(), out var address))
                {
                    var feature = context.Features.Get<IHttpConnectionFeature>();
                    if (feature is null)
                    {
                        feature = new TestConnectionFeature();
                        context.Features.Set(feature);
                    }

                    feature.RemoteIpAddress = address;
                }

                await nextMiddleware();
            });

            next(app);
        };
    }

    private sealed class TestConnectionFeature : IHttpConnectionFeature
    {
        public string ConnectionId { get; set; } = "test-connection";
        public IPAddress? LocalIpAddress { get; set; }
        public int LocalPort { get; set; }
        public IPAddress? RemoteIpAddress { get; set; }
        public int RemotePort { get; set; }
    }

    private sealed record RateLimitBody(int StatusCode, string Message);
}
