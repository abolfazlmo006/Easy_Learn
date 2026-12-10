using Easy_Learn.Application.DTOs.AdminDto;

namespace Easy_Learn.Application.Contracts.Queries
{
    /// <summary>
    /// Read model behind the admin dashboard. Implemented in the persistence
    /// layer so the dashboard service never touches the DbContext.
    /// </summary>
    public interface IAdminDashboardQuery
    {
        Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    }
}
