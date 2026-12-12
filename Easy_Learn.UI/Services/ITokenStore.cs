using Microsoft.AspNetCore.Http.Features;

namespace Easy_Learn.UI.Services;

/// <summary>
/// Server-side store for the API tokens. The raw JWT and the refresh token never go
/// into the authentication cookie/ticket; consumers ask this store for them instead.
/// </summary>
public interface ITokenStore
{
    string? Get();
    string? GetRefreshToken();
    void Set(string token);
    void SetRefreshToken(string token);
    void Clear();
}

/// <summary>Keeps the access and refresh tokens in the ASP.NET Core session.</summary>
public sealed class SessionTokenStore : ITokenStore
{
    public const string SessionKey = "access_token";
    public const string RefreshSessionKey = "refresh_token";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public SessionTokenStore(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ISession? Session =>
        _httpContextAccessor.HttpContext?.Features.Get<ISessionFeature>()?.Session;

    public string? Get() => Session?.GetString(SessionKey);

    public string? GetRefreshToken() => Session?.GetString(RefreshSessionKey);

    public void Set(string token) => Session?.SetString(SessionKey, token);

    public void SetRefreshToken(string token) => Session?.SetString(RefreshSessionKey, token);

    public void Clear()
    {
        Session?.Remove(SessionKey);
        Session?.Remove(RefreshSessionKey);
    }
}
