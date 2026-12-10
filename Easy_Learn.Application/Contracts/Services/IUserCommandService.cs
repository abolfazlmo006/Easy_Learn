using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.UserDto;

namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>Write side of admin user management: roles, lockout, confirmation and deletion.</summary>
    public interface IUserCommandService
    {
        Task<Response> UpdateRoles(UpdateUserRolesDto dto, string adminUserName, CancellationToken cancellationToken = default);
        Task<Response> ToggleLock(string userId, string adminUserName, CancellationToken cancellationToken = default);
        Task<Response> ToggleEmailConfirm(string userId, string adminUserName, CancellationToken cancellationToken = default);
        Task<Response> Delete(string userId, string adminUserName, CancellationToken cancellationToken = default);
    }
}
