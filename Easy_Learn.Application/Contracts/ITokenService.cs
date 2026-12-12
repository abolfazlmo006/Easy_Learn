using Easy_Learn.Application.Common;
using Easy_Learn.Domain.Entities;

namespace Easy_Learn.Application.Contracts;

/// <summary>
/// Issues, rotates and revokes the authentication token pair. Rotation is single-use:
/// a presented refresh token is consumed and replaced, and presenting a consumed token
/// again is treated as theft.
/// </summary>
public interface ITokenService
{
    /// <summary>Issues a new access + refresh pair (login).</summary>
    Task<AuthTokens> IssueAsync(UserEntity user, IEnumerable<string> roles, CancellationToken cancellationToken = default);

    /// <summary>Rotates <paramref name="refreshToken"/>; null when it is unknown, expired or replayed.</summary>
    Task<AuthTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>Revokes the family that <paramref name="refreshToken"/> belongs to (logout).</summary>
    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default);
}
