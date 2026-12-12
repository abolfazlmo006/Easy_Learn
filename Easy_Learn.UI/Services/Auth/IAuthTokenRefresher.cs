namespace Easy_Learn.UI.Services.Auth;

/// <summary>The new pair returned by the API's refresh endpoint.</summary>
public sealed record RefreshedTokens(string AccessToken, string RefreshToken);

/// <summary>
/// Exchanges a refresh token for a new access + refresh pair. Kept behind an interface
/// so the bearer handler can be tested without the API and so the refresh call never
/// goes through the handler that might be refreshing right now.
/// </summary>
public interface IAuthTokenRefresher
{
    /// <summary>Returns null when the refresh token is rejected (the caller must log in again).</summary>
    Task<RefreshedTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
}
