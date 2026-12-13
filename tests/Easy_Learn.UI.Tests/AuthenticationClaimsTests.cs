using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Easy_Learn.UI;
using Easy_Learn.UI.Services;
using Microsoft.AspNetCore.Http;

namespace Easy_Learn.UI.Tests;

/// <summary>
/// The auth cookie must carry only minimal claims (user id, name, role, exp) and
/// must never contain the raw JWT; the API token is read from it by CookieTokenStore.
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

public class CookieTokenStoreTests
{
    [Fact]
    public void ReadsTokenFromAuthenticatedPrincipal()
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(CookieTokenStore.AccessTokenClaimType, "jwt-value")], "Test"))
        };
        var store = new CookieTokenStore(new FakeHttpContextAccessor { HttpContext = context });

        Assert.Equal("jwt-value", store.Get());
        Assert.Equal("jwt-value", context.GetAccessToken());
        Assert.Null(store.GetRefreshToken());
    }

    [Fact]
    public void WithoutTokenOrHttpContext_FailsClosed()
    {
        var anonymous = new CookieTokenStore(new FakeHttpContextAccessor { HttpContext = new DefaultHttpContext() });
        Assert.Null(anonymous.Get());

        var noContext = new CookieTokenStore(new FakeHttpContextAccessor());
        Assert.Null(noContext.Get());

        noContext.Set("ignored");
        noContext.SetRefreshToken("ignored");
        noContext.Clear();
        Assert.Null(noContext.Get());
    }

    private sealed class FakeHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }
}
