using Easy_Learn.UI.Services;

namespace Easy_Learn.UI;

/// <summary>
/// Reads the API access token from the authenticated principal (it is carried inside
/// the encrypted authentication cookie). Returns null for anonymous requests.
/// </summary>
public static class HttpContextTokenExtensions
{
    public static string? GetAccessToken(this HttpContext context)
    {
        if (context is null)
        {
            return null;
        }

        return context.User?.FindFirst(CookieTokenStore.AccessTokenClaimType)?.Value;
    }
}
