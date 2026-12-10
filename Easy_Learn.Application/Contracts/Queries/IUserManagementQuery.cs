using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.UserDto;

namespace Easy_Learn.Application.Contracts.Queries
{
    /// <summary>
    /// Read model for the admin user-management list. Implemented in the
    /// persistence layer so the service never touches the DbContext.
    /// </summary>
    public interface IUserManagementQuery
    {
        Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status, CancellationToken cancellationToken = default);
    }
}
