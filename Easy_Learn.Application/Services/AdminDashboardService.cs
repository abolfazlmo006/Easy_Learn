using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Admin dashboard statistics. The aggregate queries live in
    /// <see cref="IAdminDashboardQuery"/> (persistence layer).
    /// </summary>
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IAdminDashboardQuery _query;

        public AdminDashboardService(IAdminDashboardQuery query)
        {
            _query = query;
        }

        public Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
            => _query.GetDashboardAsync(cancellationToken: cancellationToken);
    }
}
