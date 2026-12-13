using System.Net;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Auth;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// The bearer handler attaches the API access token read from the authenticated
/// principal, and never mutates shared HttpClient defaults.
/// </summary>
public sealed class BearerTokenHandlerTests
{
    private sealed class FakeTokenStore : ITokenStore
    {
        public FakeTokenStore(string? accessToken) => AccessToken = accessToken;

        public string? AccessToken { get; private set; }

        public string? Get() => AccessToken;

        public string? GetRefreshToken() => null;

        public void Set(string token) => AccessToken = token;

        public void SetRefreshToken(string token) { }

        public void Clear() => AccessToken = null;
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public List<string?> Authorizations { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Authorizations.Add(request.Headers.Authorization?.Parameter);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    [Fact]
    public async Task SendAsync_WithToken_AttachesBearerAuthorizationHeader()
    {
        var inner = new CapturingHandler();
        var handler = new BearerTokenHandler(new FakeTokenStore("jwt-token")) { InnerHandler = inner };

        await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal("jwt-token", inner.Authorizations.Single());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task SendAsync_WithoutToken_SendsRequestWithoutAuthorizationHeader(string? token)
    {
        var inner = new CapturingHandler();
        var handler = new BearerTokenHandler(new FakeTokenStore(token)) { InnerHandler = inner };

        var response = await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(inner.Authorizations.Single());
    }

    [Fact]
    public async Task SendAsync_DoesNotMutateDefaultRequestHeaders()
    {
        var inner = new CapturingHandler();
        var handler = new BearerTokenHandler(new FakeTokenStore("jwt-token")) { InnerHandler = inner };
        var client = new HttpClient(handler);

        await client.GetAsync("https://api.test/api/Course");

        Assert.Empty(client.DefaultRequestHeaders);
    }
}
