using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Easy_Learn.Infrastructure.Services;

/// <summary>
/// Infrastructure implementation of <see cref="IUserAccountManager"/>: every call is
/// delegated to ASP.NET Identity's <see cref="UserManager{TUser}"/>, which owns the EF
/// user store. Application use cases see only the interface.
/// </summary>
public sealed class UserAccountManager : IUserAccountManager
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly SignInManager<UserEntity> _signInManager;

    public UserAccountManager(UserManager<UserEntity> userManager, SignInManager<UserEntity> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public Task<UserEntity?> FindByNameAsync(string userName, CancellationToken cancellationToken = default) => _userManager.FindByNameAsync(userName);

    public Task<UserEntity?> FindByIdAsync(string userId, CancellationToken cancellationToken = default) => _userManager.FindByIdAsync(userId);

    public Task<UserEntity?> FindByEmailAsync(string email, CancellationToken cancellationToken = default) => _userManager.FindByEmailAsync(email);

    public Task<IList<string>> GetRolesAsync(UserEntity user, CancellationToken cancellationToken = default) => _userManager.GetRolesAsync(user);

    public Task<bool> IsInRoleAsync(UserEntity user, string role, CancellationToken cancellationToken = default) => _userManager.IsInRoleAsync(user, role);

    public Task<IList<UserEntity>> GetUsersInRoleAsync(string role, CancellationToken cancellationToken = default) => _userManager.GetUsersInRoleAsync(role);

    public Task<IdentityResult> AddToRoleAsync(UserEntity user, string role, CancellationToken cancellationToken = default) => _userManager.AddToRoleAsync(user, role);

    public Task<IdentityResult> AddToRolesAsync(UserEntity user, IEnumerable<string> roles, CancellationToken cancellationToken = default) => _userManager.AddToRolesAsync(user, roles);

    public Task<IdentityResult> RemoveFromRolesAsync(UserEntity user, IEnumerable<string> roles, CancellationToken cancellationToken = default) => _userManager.RemoveFromRolesAsync(user, roles);

    public Task<IdentityResult> CreateAsync(UserEntity user, string password, CancellationToken cancellationToken = default) => _userManager.CreateAsync(user, password);

    public Task<IdentityResult> UpdateAsync(UserEntity user, CancellationToken cancellationToken = default) => _userManager.UpdateAsync(user);

    public Task<IdentityResult> DeleteAsync(UserEntity user, CancellationToken cancellationToken = default) => _userManager.DeleteAsync(user);

    public Task<IdentityResult> SetLockoutEndDateAsync(UserEntity user, DateTimeOffset? endDate, CancellationToken cancellationToken = default) => _userManager.SetLockoutEndDateAsync(user, endDate);

    public Task<SignInResult> CheckPasswordSignInAsync(UserEntity user, string password, bool lockoutOnFailure, CancellationToken cancellationToken = default) => _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure);

    public Task<IdentityResult> ChangePasswordAsync(UserEntity user, string currentPassword, string newPassword, CancellationToken cancellationToken = default) => _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

    public Task<string> GenerateEmailConfirmationTokenAsync(UserEntity user, CancellationToken cancellationToken = default) => _userManager.GenerateEmailConfirmationTokenAsync(user);

    public Task<IdentityResult> ConfirmEmailAsync(UserEntity user, string token, CancellationToken cancellationToken = default) => _userManager.ConfirmEmailAsync(user, token);

    public Task<string> GeneratePasswordResetTokenAsync(UserEntity user, CancellationToken cancellationToken = default) => _userManager.GeneratePasswordResetTokenAsync(user);

    public Task<IdentityResult> ResetPasswordAsync(UserEntity user, string token, string newPassword, CancellationToken cancellationToken = default) => _userManager.ResetPasswordAsync(user, token, newPassword);
}
