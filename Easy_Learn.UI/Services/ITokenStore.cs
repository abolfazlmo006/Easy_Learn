using Microsoft.AspNetCore.Http.Features;

namespace Easy_Learn.UI.Services;

/// <summary>
/// Server-side store for the API access token. The raw JWT never goes into the
/// authentication cookie/ticket; consumers ask this store for it instead.
/// </summary>
public interface ITokenStore
{
    string? Get();
    void Set(string token);
    void Clear();
}

/// <summary>Keeps the access token in the ASP.NET Core session.</summary>
public sealed class SessionTokenStore : ITokenStore
{
    public const string SessionKey = "access_token";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public SessionTokenStore(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ISession? Session =>
        _httpContextAccessor.HttpContext?.Features.Get<ISessionFeature>()?.Session;

    public string? Get() => Session?.GetString(SessionKey);

    public void Set(string token) => Session?.SetString(SessionKey, token);

    public void Clear() => Session?.Remove(SessionKey);
}
