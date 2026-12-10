using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Easy_Learn.UI;
using Easy_Learn.UI.Services;
using Microsoft.AspNetCore.Http;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// The auth cookie must carry only minimal claims (user id, name, role, exp) and
/// must never contain the raw JWT. The API token lives server-side in the session.
/// </summary>
public class AuthenticationClaimsTests
{
    private const string RawJwt = "eyJhbGciOiJIUzI1NiJ9.raw-jwt-payload.signature";

    [Fact]
    public void Build_UsesUserIdInNameIdentifier_NotRawToken()
    {
        var token = new JwtSecurityToken(claims: new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(ClaimTypes.Name, "alice"),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim(JwtRegisteredClaimNames.Exp, "1700000000"),
            // Simulates the raw JWT being present in the source claim set; the
            // builder must never copy it into the cookie claims.
            new Claim("raw_token", RawJwt)
        });

        var claims = AuthenticationClaims.Build(token, "Alice A.");

        Assert.Equal("user-123", claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.DoesNotContain(claims, c => c.Value == RawJwt);
        Assert.DoesNotContain(claims, c => c.Value.Contains(RawJwt));
        Assert.Contains(claims, c => c.Type == ClaimTypes.Name && c.Value == "alice");
        Assert.Contains(claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        Assert.Contains(claims, c => c.Type == JwtRegisteredClaimNames.Exp);
    }

    [Fact]
    public void Build_FallsBackToSubClaimForUserId()
    {
        var token = new JwtSecurityToken(claims: new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, "user-456"),
            new Claim(JwtRegisteredClaimNames.UniqueName, "bob")
        });

        var claims = AuthenticationClaims.Build(token, null);

        Assert.Equal("user-456", claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Contains(claims, c => c.Type == ClaimTypes.Name && c.Value == "bob");
    }

    [Fact]
    public void GetAccessToken_WithoutSession_FailsClosed()
    {
        var context = new DefaultHttpContext();

        Assert.Null(context.GetAccessToken());
    }
}

public class SessionTokenStoreTests
{
    [Fact]
    public void RoundTripsTokenInSession()
    {
        var context = new DefaultHttpContext { Session = new InMemorySession() };
        var store = new SessionTokenStore(new FakeHttpContextAccessor { HttpContext = context });

        store.Set("jwt-value");
        Assert.Equal("jwt-value", store.Get());
        // Same expression the hubs use: Context.GetHttpContext()?.GetAccessToken()
        Assert.Equal("jwt-value", context.GetAccessToken());

        store.Clear();
        Assert.Null(store.Get());
        Assert.Null(context.GetAccessToken());
    }

    [Fact]
    public void WithoutHttpContext_FailsClosed()
    {
        var store = new SessionTokenStore(new FakeHttpContextAccessor());

        Assert.Null(store.Get());
        store.Set("ignored");
        store.Clear();
        Assert.Null(store.Get());
    }

    private sealed class FakeHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    private sealed class InMemorySession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public bool IsAvailable => true;
        public string Id => "test-session";
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);
        public void Set(string key, byte[] value) => _store[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _store.TryGetValue(key, out value!);
    }
}
