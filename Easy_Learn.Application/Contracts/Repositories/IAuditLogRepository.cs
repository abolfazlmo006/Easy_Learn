using Easy_Learn.Application.Common;
using Easy_Learn.Domain.Entities;

namespace Easy_Learn.Application.Contracts.Repositories
{
    /// <summary>
    /// Persistence boundary for audit logs. Writes are staged with <see cref="Add"/>
    /// and committed by <c>IUnitOfWork.SaveChangesAsync</c>.
    /// </summary>
    public interface IAuditLogRepository
    {
        Task Add(AuditLogEntity entity, CancellationToken cancellationToken = default);
        Task<List<AuditLogEntity>> GetLogs(int limit = 200, CancellationToken cancellationToken = default);
        Task<PagedDto<AuditLogEntity>> GetPagedLogs(int page, int pageSize, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default);
        Task<AuditLogEntity> GetLogById(long id, CancellationToken cancellationToken = default);
        Task<List<AuditLogEntity>> GetFilteredLogs(int limit, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default);
        Task<string> ExportCsv(string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default);
    }
}
