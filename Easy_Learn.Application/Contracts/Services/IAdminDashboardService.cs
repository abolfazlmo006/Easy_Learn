using Easy_Learn.Application.DTOs.AdminDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    }
}
