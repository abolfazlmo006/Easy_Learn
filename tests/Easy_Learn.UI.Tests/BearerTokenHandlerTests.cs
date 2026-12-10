using System.Net;
using System.Net.Http.Headers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Auth;
using Microsoft.AspNetCore.Http;

namespace Easy_Learn.UI.Tests;

public sealed class BearerTokenHandlerTests
{
    private sealed class FakeTokenStore : ITokenStore
    {
        private string? _token;

        public FakeTokenStore(string? token) => _token = token;

        public string? Get() => _token;

        public void Set(string token) => _token = token;

        public void Clear() => _token = null;
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private static (HttpClient Client, RecordingHandler Inner) CreateClient(string? token)
    {
        var inner = new RecordingHandler();
        var handler = new BearerTokenHandler(new FakeTokenStore(token)) { InnerHandler = inner };
        return (new HttpClient(handler), inner);
    }

    [Fact]
    public async Task SendAsync_WithSessionToken_AttachesBearerAuthorizationHeader()
    {
        var (client, inner) = CreateClient("jwt-token");

        await client.GetAsync("https://api.test/api/Course");

        var authorization = Assert.IsType<AuthenticationHeaderValue>(inner.LastRequest!.Headers.Authorization);
        Assert.Equal("Bearer", authorization.Scheme);
        Assert.Equal("jwt-token", authorization.Parameter);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task SendAsync_WithoutSessionToken_SendsRequestWithoutAuthorizationHeader(string? token)
    {
        var (client, inner) = CreateClient(token);

        var response = await client.GetAsync("https://api.test/api/Course");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(inner.LastRequest!.Headers.Authorization);
    }

    [Fact]
    public async Task SendAsync_WithNoHttpContext_SendsRequestWithoutAuthorizationHeader()
    {
        // Outside a request (or when the ambient context is gone) the session
        // backed store returns null; the request must still be sent, unauthenticated.
        var httpContextAccessor = new HttpContextAccessor { HttpContext = null };
        var inner = new RecordingHandler();
        var handler = new BearerTokenHandler(new SessionTokenStore(httpContextAccessor))
        {
            InnerHandler = inner
        };

        var response = await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(inner.LastRequest!.Headers.Authorization);
    }
}
