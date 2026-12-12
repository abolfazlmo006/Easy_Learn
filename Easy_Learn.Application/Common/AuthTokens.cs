namespace Easy_Learn.Application.Common
{
    /// <summary>
    /// The pair the API hands back on login and refresh. The access token is the short-lived
    /// JWT; the refresh token is an opaque value whose hash alone is stored server-side.
    /// </summary>
    public sealed record AuthTokens(string AccessToken, string RefreshToken, DateTime RefreshTokenExpiresAt);
}
