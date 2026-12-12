using System.Net;
using System.Net.Http.Headers;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Auth;
using Microsoft.AspNetCore.Http;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// The bearer handler attaches the session token, and on a single 401 it refreshes the
/// pair once, updates the session and retries the request exactly once. A failed
/// refresh clears the session and asks for re-login; a second 401 never loops.
/// </summary>
public sealed class BearerTokenHandlerTests
{
    private sealed class FakeTokenStore : ITokenStore
    {
        public FakeTokenStore(string? accessToken, string? refreshToken = null)
        {
            AccessToken = accessToken;
            RefreshToken = refreshToken;
        }

        public string? AccessToken { get; private set; }
        public string? RefreshToken { get; private set; }

        public string? Get() => AccessToken;

        public string? GetRefreshToken() => RefreshToken;

        public void Set(string token) => AccessToken = token;

        public void SetRefreshToken(string token) => RefreshToken = token;

        public void Clear()
        {
            AccessToken = null;
            RefreshToken = null;
        }
    }

    private sealed class FakeRefresher : IAuthTokenRefresher
    {
        private readonly RefreshedTokens? _result;

        public FakeRefresher(RefreshedTokens? result) => _result = result;

        public int Calls { get; private set; }
        public string? LastRefreshToken { get; private set; }

        public Task<RefreshedTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            Calls++;
            LastRefreshToken = refreshToken;
            return Task.FromResult(_result);
        }
    }

    private sealed class GatedRefresher : IAuthTokenRefresher
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<RefreshedTokens?> _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _calls;

        public Task Started => _started.Task;

        public int Calls => Volatile.Read(ref _calls);

        public void Release(RefreshedTokens? result) => _gate.TrySetResult(result);

        public async Task<RefreshedTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            _started.TrySetResult();
            return await _gate.Task;
        }
    }

    private sealed class ScriptedHandler : HttpMessageHandler
    {
        private readonly Func<int, HttpResponseMessage> _respond;
        private readonly object _sync = new();
        private readonly TaskCompletionSource _secondRequestSent =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ScriptedHandler(Func<int, HttpResponseMessage> respond) => _respond = respond;

        public List<string?> Authorizations { get; } = new();
        public List<string?> Bodies { get; } = new();

        /// <summary>Completes when the second request (the second concurrent 401) is sent.</summary>
        public Task SecondRequestSent => _secondRequestSent.Task;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var authorization = request.Headers.Authorization?.Parameter;
            var body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            int index;
            lock (_sync)
            {
                Authorizations.Add(authorization);
                Bodies.Add(body);
                index = Authorizations.Count - 1;
                if (Authorizations.Count == 2)
                {
                    _secondRequestSent.TrySetResult();
                }
            }

            return _respond(index);
        }
    }

    private static HttpResponseMessage Ok() => new(HttpStatusCode.OK);

    private static HttpResponseMessage Unauthorized() => new(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task SendAsync_WithSessionToken_AttachesBearerAuthorizationHeader()
    {
        var inner = new ScriptedHandler(_ => Ok());
        var handler = new BearerTokenHandler(
            new FakeTokenStore("jwt-token"),
            new FakeRefresher(null))
        { InnerHandler = inner };

        await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal("jwt-token", inner.Authorizations.Single());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task SendAsync_WithoutSessionToken_SendsRequestWithoutAuthorizationHeader(string? token)
    {
        var inner = new ScriptedHandler(_ => Ok());
        var handler = new BearerTokenHandler(new FakeTokenStore(token), new FakeRefresher(null))
        {
            InnerHandler = inner
        };

        var response = await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(inner.Authorizations.Single());
    }

    [Fact]
    public async Task SendAsync_WithNoHttpContext_SendsRequestWithoutAuthorizationHeader()
    {
        // Outside a request (or when the ambient context is gone) the session
        // backed store returns null; the request must still be sent, unauthenticated.
        var httpContextAccessor = new HttpContextAccessor { HttpContext = null };
        var inner = new ScriptedHandler(_ => Ok());
        var handler = new BearerTokenHandler(
            new SessionTokenStore(httpContextAccessor),
            new FakeRefresher(null))
        { InnerHandler = inner };

        var response = await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(inner.Authorizations.Single());
    }

    [Fact]
    public async Task SendAsync_On401_RefreshesOnceUpdatesSessionAndRetriesOnce()
    {
        var store = new FakeTokenStore("old-access", "old-refresh");
        var refresher = new FakeRefresher(new RefreshedTokens("new-access", "new-refresh"));
        var inner = new ScriptedHandler(index => index == 0 ? Unauthorized() : Ok());
        var handler = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        var response = await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, inner.Authorizations.Count);
        Assert.Equal("old-access", inner.Authorizations[0]);
        Assert.Equal("new-access", inner.Authorizations[1]);
        Assert.Equal(1, refresher.Calls);
        Assert.Equal("old-refresh", refresher.LastRefreshToken);
        Assert.Equal("new-access", store.Get());
        Assert.Equal("new-refresh", store.GetRefreshToken());
    }

    [Fact]
    public async Task SendAsync_On401_ResendsTheRequestBody()
    {
        var store = new FakeTokenStore("old-access", "old-refresh");
        var refresher = new FakeRefresher(new RefreshedTokens("new-access", "new-refresh"));
        var inner = new ScriptedHandler(index => index == 0 ? Unauthorized() : Ok());
        var handler = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        using var content = new StringContent("{\"value\":42}");
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/json");
        await new HttpClient(handler).PostAsync("https://api.test/api/Course", content);

        Assert.Equal(2, inner.Bodies.Count);
        Assert.Equal("{\"value\":42}", inner.Bodies[0]);
        Assert.Equal("{\"value\":42}", inner.Bodies[1]);
    }

    [Fact]
    public async Task SendAsync_WhenRefreshFails_ClearsSessionAndThrowsSessionExpired()
    {
        var store = new FakeTokenStore("old-access", "old-refresh");
        var refresher = new FakeRefresher(null);
        var inner = new ScriptedHandler(_ => Unauthorized());
        var handler = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        await Assert.ThrowsAsync<SessionExpiredException>(
            () => new HttpClient(handler).GetAsync("https://api.test/api/Course"));

        Assert.Single(inner.Authorizations);
        Assert.Equal(1, refresher.Calls);
        Assert.Null(store.Get());
        Assert.Null(store.GetRefreshToken());
    }

    [Fact]
    public async Task SendAsync_WithoutRefreshToken_ClearsSessionAndThrowsSessionExpired()
    {
        var store = new FakeTokenStore("old-access", refreshToken: null);
        var refresher = new FakeRefresher(new RefreshedTokens("new-access", "new-refresh"));
        var inner = new ScriptedHandler(_ => Unauthorized());
        var handler = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        await Assert.ThrowsAsync<SessionExpiredException>(
            () => new HttpClient(handler).GetAsync("https://api.test/api/Course"));

        Assert.Equal(0, refresher.Calls);
        Assert.Null(store.Get());
    }

    [Fact]
    public async Task SendAsync_WhenRetryIsAlso401_ClearsSessionAndThrowsSessionExpired()
    {
        var store = new FakeTokenStore("old-access", "old-refresh");
        var refresher = new FakeRefresher(new RefreshedTokens("new-access", "new-refresh"));
        var inner = new ScriptedHandler(_ => Unauthorized());
        var handler = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        await Assert.ThrowsAsync<SessionExpiredException>(
            () => new HttpClient(handler).GetAsync("https://api.test/api/Course"));

        // One refresh, one retry, then the session ends: no loop.
        Assert.Equal(2, inner.Authorizations.Count);
        Assert.Equal(1, refresher.Calls);
        Assert.Null(store.Get());
        Assert.Null(store.GetRefreshToken());
    }

    [Fact]
    public async Task SendAsync_WhenAnotherRequestAlreadyRefreshed_RetriesWithoutRefreshingAgain()
    {
        // Simulates the race: while this request was in flight another one rotated the
        // session. The handler must reuse the new token instead of rotating a second
        // time (which the API would treat as reuse and punish by revoking the family).
        var store = new FakeTokenStore("old-access", "old-refresh");
        var refresher = new FakeRefresher(new RefreshedTokens("unused", "unused"));
        var inner = new ScriptedHandler(index =>
        {
            if (index == 0)
            {
                store.Set("already-refreshed");
                store.SetRefreshToken("already-rotated");
                return Unauthorized();
            }

            return Ok();
        });
        var handler = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        var response = await new HttpClient(handler).GetAsync("https://api.test/api/Course");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, inner.Authorizations.Count);
        Assert.Equal("already-refreshed", inner.Authorizations[1]);
        Assert.Equal(0, refresher.Calls);
    }

    [Fact]
    public async Task SingleFlight_ConcurrentCallers_AwaitTheSameRefresh()
    {
        var gated = new GatedRefresher();
        using var refresher = new SingleFlightAuthTokenRefresher(gated);

        var first = refresher.RefreshAsync("old-refresh", CancellationToken.None);
        await gated.Started;
        var second = refresher.RefreshAsync("old-refresh", CancellationToken.None);

        Assert.Equal(1, gated.Calls);

        gated.Release(new RefreshedTokens("new-access", "new-refresh"));
        var results = await Task.WhenAll(first, second);

        Assert.All(results, result => Assert.Equal("new-access", result!.AccessToken));
        Assert.Equal(1, gated.Calls);
    }

    [Fact]
    public async Task SendAsync_TwoConcurrent401s_RefreshesOnceAndRetriesBoth()
    {
        var store = new FakeTokenStore("old-access", "old-refresh");
        var gated = new GatedRefresher();
        using var refresher = new SingleFlightAuthTokenRefresher(gated);
        var inner = new ScriptedHandler(index => index < 2 ? Unauthorized() : Ok());
        var handler1 = new BearerTokenHandler(store, refresher) { InnerHandler = inner };
        var handler2 = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        var first = new HttpClient(handler1).GetAsync("https://api.test/api/Course");
        await gated.Started;
        var second = new HttpClient(handler2).GetAsync("https://api.test/api/Course");
        await inner.SecondRequestSent;

        gated.Release(new RefreshedTokens("new-access", "new-refresh"));
        var responses = await Task.WhenAll(first, second);

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(1, gated.Calls);
        Assert.Equal(2, inner.Authorizations.Count(token => token == "new-access"));
        Assert.Equal("new-access", store.Get());
        Assert.Equal("new-refresh", store.GetRefreshToken());
    }

    [Fact]
    public async Task SendAsync_TwoConcurrent401s_WhenRefreshFails_EndsTheSessionOnce()
    {
        var store = new FakeTokenStore("old-access", "old-refresh");
        var gated = new GatedRefresher();
        using var refresher = new SingleFlightAuthTokenRefresher(gated);
        var inner = new ScriptedHandler(_ => Unauthorized());
        var handler1 = new BearerTokenHandler(store, refresher) { InnerHandler = inner };
        var handler2 = new BearerTokenHandler(store, refresher) { InnerHandler = inner };

        var first = Assert.ThrowsAsync<SessionExpiredException>(
            () => new HttpClient(handler1).GetAsync("https://api.test/api/Course"));
        await gated.Started;
        var second = Assert.ThrowsAsync<SessionExpiredException>(
            () => new HttpClient(handler2).GetAsync("https://api.test/api/Course"));
        await inner.SecondRequestSent;

        gated.Release(null);
        await Task.WhenAll(first, second);

        // One refresh attempt for the whole burst: no second rotation, no repeated revoke.
        Assert.Equal(1, gated.Calls);
        Assert.Null(store.Get());
        Assert.Null(store.GetRefreshToken());
    }
}
