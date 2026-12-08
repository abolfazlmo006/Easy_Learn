using Easy_learn.WebApi.DTOs.AdminDto;
using Easy_learn.WebApi.Services.Base;

namespace Easy_learn.WebApi.Contracts.Services
{
    public interface IAdminCourseService
    {
        Task<PagedDto<AdminCourseListDto>> GetPaged(int page, int pageSize, string search, string status);
        Task<Response> Reject(int id, string reason, string adminUserName);
    }
}
