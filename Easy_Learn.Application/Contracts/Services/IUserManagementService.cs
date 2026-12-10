using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IUserManagementService
    {
        /// <summary>Users with filters and paging</summary>
        Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status, CancellationToken cancellationToken = default);
        Task<GetUserDetailDto> GetById(string userId, CancellationToken cancellationToken = default);
        Task<Response> UpdateRoles(UpdateUserRolesDto dto, string adminUserName, CancellationToken cancellationToken = default);
        Task<Response> ToggleLock(string userId, string adminUserName, CancellationToken cancellationToken = default);
        Task<Response> ToggleEmailConfirm(string userId, string adminUserName, CancellationToken cancellationToken = default);
        Task<Response> Delete(string userId, string adminUserName, CancellationToken cancellationToken = default);
    }
}
