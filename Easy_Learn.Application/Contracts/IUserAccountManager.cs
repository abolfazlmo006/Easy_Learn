using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Easy_Learn.Application.Contracts;

/// <summary>
/// Application-facing seam over ASP.NET Identity. Infrastructure owns
/// <see cref="Microsoft.AspNetCore.Identity.UserManager{TUser}"/> and the EF stores, so
/// application use cases depend on this interface instead of the Identity/EF implementation.
/// The shape mirrors exactly the operations the use cases need, no more.
/// </summary>
/// <remarks>
/// Identity's <c>UserManager</c> API has no cancellation support of its own, so implementations
/// accept the token for contract consistency and forward it where the underlying store allows.
/// </remarks>
public interface IUserAccountManager
{
    Task<UserEntity?> FindByNameAsync(string userName, CancellationToken cancellationToken = default);
    Task<UserEntity?> FindByIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserEntity?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<IList<string>> GetRolesAsync(UserEntity user, CancellationToken cancellationToken = default);
    Task<bool> IsInRoleAsync(UserEntity user, string role, CancellationToken cancellationToken = default);
    Task<IList<UserEntity>> GetUsersInRoleAsync(string role, CancellationToken cancellationToken = default);

    Task<IdentityResult> AddToRoleAsync(UserEntity user, string role, CancellationToken cancellationToken = default);
    Task<IdentityResult> AddToRolesAsync(UserEntity user, IEnumerable<string> roles, CancellationToken cancellationToken = default);
    Task<IdentityResult> RemoveFromRolesAsync(UserEntity user, IEnumerable<string> roles, CancellationToken cancellationToken = default);

    Task<IdentityResult> CreateAsync(UserEntity user, string password, CancellationToken cancellationToken = default);
    Task<IdentityResult> UpdateAsync(UserEntity user, CancellationToken cancellationToken = default);
    Task<IdentityResult> DeleteAsync(UserEntity user, CancellationToken cancellationToken = default);
    Task<IdentityResult> SetLockoutEndDateAsync(UserEntity user, DateTimeOffset? endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates the password through Identity's sign-in manager so a wrong password
    /// counts toward the per-account lockout, a locked account is reported as
    /// <see cref="SignInResult.IsLockedOut"/>, and an unconfirmed email as
    /// <see cref="SignInResult.IsNotAllowed"/>.
    /// </summary>
    Task<SignInResult> CheckPasswordSignInAsync(UserEntity user, string password, bool lockoutOnFailure, CancellationToken cancellationToken = default);
    Task<IdentityResult> ChangePasswordAsync(UserEntity user, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    Task<string> GenerateEmailConfirmationTokenAsync(UserEntity user, CancellationToken cancellationToken = default);
    Task<IdentityResult> ConfirmEmailAsync(UserEntity user, string token, CancellationToken cancellationToken = default);
    Task<string> GeneratePasswordResetTokenAsync(UserEntity user, CancellationToken cancellationToken = default);
    Task<IdentityResult> ResetPasswordAsync(UserEntity user, string token, string newPassword, CancellationToken cancellationToken = default);
}
