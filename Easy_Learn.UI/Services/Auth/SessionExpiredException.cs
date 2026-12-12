namespace Easy_Learn.UI.Services.Auth;

/// <summary>
/// The API session can no longer be renewed (the refresh token was missing, rejected
/// or already consumed). The bearer handler has cleared the token store; the UI error
/// middleware signs the cookie out and redirects to the login page.
/// </summary>
public sealed class SessionExpiredException : Exception
{
    public SessionExpiredException()
        : base("The API session expired and could not be refreshed; the user must sign in again.")
    {
    }
}
