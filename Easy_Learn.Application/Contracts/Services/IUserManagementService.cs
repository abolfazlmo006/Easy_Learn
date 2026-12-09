using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IUserManagementService
    {
        /// <summary>Users with filters and paging</summary>
        Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status);
        Task<GetUserDetailDto> GetById(string userId);
        Task<Response> UpdateRoles(UpdateUserRolesDto dto, string adminUserName);
        Task<Response> ToggleLock(string userId, string adminUserName);
        Task<Response> ToggleEmailConfirm(string userId, string adminUserName);
        Task<Response> Delete(string userId, string adminUserName);
    }
}
