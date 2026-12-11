using Easy_Learn.Domain.Entities;

namespace Easy_Learn.Application.Contracts;

/// <summary>
/// The authenticated caller, resolved once from the principal instead of every
/// service re-parsing claims or trusting a user name passed from the controller.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Identity user id (the JWT <c>sub</c> / <see cref="System.Security.Claims.ClaimTypes.NameIdentifier"/>).</summary>
    string? UserId { get; }

    string? UserName { get; }

    bool IsInRole(string role);

    /// <summary>
    /// The current caller's user entity, resolved through the Identity seam and
    /// cached for the lifetime of the request scope. Use this instead of
    /// <c>IUserAccountManager.FindByNameAsync(ICurrentUser.UserName)</c>; lookups of
    /// a <em>different</em> user must keep using the explicit name and are not cached.
    /// </summary>
    Task<UserEntity?> GetUserAsync(CancellationToken cancellationToken = default);
}
