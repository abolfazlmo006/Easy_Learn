using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IAdminCourseService
    {
        Task<PagedDto<AdminCourseListDto>> GetPaged(int page, int pageSize, string search, string status, CancellationToken cancellationToken = default);
        Task<Response> Reject(int id, string reason, string adminUserName, CancellationToken cancellationToken = default);
    }
}
