using Easy_learn.WebApi.DTOs.AdminDto;

namespace Easy_learn.WebApi.Contracts.Services
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardDto> GetDashboardAsync();
    }
}
