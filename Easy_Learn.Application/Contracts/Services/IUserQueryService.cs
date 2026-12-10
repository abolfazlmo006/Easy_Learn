using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.UserDto;

namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>Read side of admin user management.</summary>
    public interface IUserQueryService
    {
        /// <summary>Users with filters and paging</summary>
        Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status, CancellationToken cancellationToken = default);
        Task<GetUserDetailDto> GetById(string userId, CancellationToken cancellationToken = default);
    }
}
