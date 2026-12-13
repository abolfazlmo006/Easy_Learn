using System.Security.Claims;

namespace Easy_Learn.UI.Services;

/// <summary>
/// Store for the API tokens used by the UI. The access token travels inside the
/// encrypted authentication cookie; the cookie is written by the authentication
/// controller, so consumers only read from this store.
/// </summary>
public interface ITokenStore
{
    string? Get();
    string? GetRefreshToken();
    void Set(string token);
    void SetRefreshToken(string token);
    void Clear();
}

/// <summary>
/// Reads the API access token from the signed-in principal. The authentication cookie
/// is encrypted and HttpOnly, so the token never reaches the browser's JavaScript.
/// There is no refresh token in this flow: an expired token means signing in again.
/// </summary>
public sealed class CookieTokenStore : ITokenStore
{
    public const string AccessTokenClaimType = "access_token";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CookieTokenStore(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public string? Get() => User?.FindFirst(AccessTokenClaimType)?.Value;

    public string? GetRefreshToken() => null;

    // The cookie is the source of truth and is signed in/out by AuthenticationController,
    // so mutating the store directly would be misleading.
    public void Set(string token) { }

    public void SetRefreshToken(string token) { }

    public void Clear() { }
}
