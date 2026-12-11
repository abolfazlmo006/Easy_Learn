namespace Easy_Learn.Application.Common;

/// <summary>
/// One resolution rule for use cases that receive a user name: the authenticated
/// caller is served from the request-scoped <see cref="ICurrentUser"/> cache, while
/// any other user (admin editing an account, login by a supplied name) is looked up
/// by the explicit name and is never cached.
/// </summary>
public static class CurrentUserExtensions
{
    public static Task<UserEntity?> FindUserAsync(
        this ICurrentUser currentUser,
        IUserAccountManager userAccountManager,
        string? userName,
        CancellationToken cancellationToken = default)
    {
        // Name equality is the only case where the cached caller is provably the
        // requested user; everything else keeps the uncached explicit lookup.
        if (!string.IsNullOrEmpty(userName) && userName == currentUser.UserName)
        {
            return currentUser.GetUserAsync(cancellationToken);
        }

        return userAccountManager.FindByNameAsync(userName!, cancellationToken);
    }
}
