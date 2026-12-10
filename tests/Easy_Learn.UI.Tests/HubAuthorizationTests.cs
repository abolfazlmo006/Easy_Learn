using System.Net;
using System.Security.Claims;
using Easy_Learn.UI.Hubs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// Hubs are browser-facing and the browser already carries the auth cookie, so
/// SignalR negotiation must be authorized by cookie alone: anonymous requests are
/// rejected before a connection exists, authenticated ones negotiate normally.
/// </summary>
public sealed class HubAuthorizationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HubAuthorizationTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/commentHub")]
    [InlineData("/answersHub")]
    [InlineData("/cartHub")]
    public async Task Negotiate_Anonymous_IsRejected(string hubPath)
    {
        using var client = CreateClient();

        using var response = await NegotiateAsync(client, hubPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/commentHub")]
    [InlineData("/answersHub")]
    [InlineData("/cartHub")]
    public async Task Negotiate_WithAuthCookie_Succeeds(string hubPath)
    {
        using var client = CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", CreateAuthCookie());

        using var response = await NegotiateAsync(client, hubPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(typeof(CommentHub))]
    [InlineData(typeof(AnswersHub))]
    [InlineData(typeof(CartHub))]
    public void Hub_CarriesAuthorizeAttribute(Type hubType)
    {
        Assert.True(
            hubType.IsDefined(typeof(AuthorizeAttribute), inherit: true),
            $"{hubType.Name} must be decorated with [Authorize].");
    }

    private HttpClient CreateClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static Task<HttpResponseMessage> NegotiateAsync(HttpClient client, string hubPath) =>
        client.PostAsync($"{hubPath}/negotiate?negotiateVersion=1", content: null);

    private string CreateAuthCookie()
    {
        var options = _factory.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "test-user-id"),
                new Claim(ClaimTypes.Name, "test-user")
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);

        var ticket = new AuthenticationTicket(
            new ClaimsPrincipal(identity),
            CookieAuthenticationDefaults.AuthenticationScheme);

        return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";
    }
}
