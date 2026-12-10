using Easy_Learn.UI.Services;
using Microsoft.AspNetCore.Http.Features;

namespace Easy_Learn.UI;

/// <summary>
/// Reads the API access token from the server-side session. Returns null when the
/// session is missing/expired, so callers fail closed instead of falling back to a
/// stale token.
/// </summary>
public static class HttpContextTokenExtensions
{
    public static string? GetAccessToken(this HttpContext context)
    {
        if (context is null)
        {
            return null;
        }

        // Read the feature directly: HttpContext.Session throws when session is not
        // configured (for example on some SignalR connection contexts).
        var token = context.Features.Get<ISessionFeature>()?.Session?.GetString(SessionTokenStore.SessionKey);
        if (!string.IsNullOrEmpty(token))
        {
            return token;
        }

        return context.RequestServices?.GetService<ITokenStore>()?.Get();
    }
}
