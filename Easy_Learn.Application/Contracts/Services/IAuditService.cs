using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;

namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>
    /// Records important user actions and unknown errors for the admin report.
    /// Persistence is an infrastructure concern.
    /// </summary>
    public interface IAuditService
    {
        Task LogAsync(string userName, string action, string description = null, string ipAddress = null, CancellationToken cancellationToken = default);
        /// <summary>Record an error with technical details (stack trace or HTTP request)</summary>
        Task LogErrorAsync(string source, string description, string details, string userName = null, string ipAddress = null, CancellationToken cancellationToken = default);
        Task<List<AuditLogDto>> GetLogs(int limit = 200, CancellationToken cancellationToken = default);
        /// <summary>Report with filters: action type, user, day range and text search</summary>
        Task<List<AuditLogDto>> GetFilteredLogs(int limit, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default);
        /// <summary>Paged report with the same filters</summary>
        Task<PagedDto<AuditLogDto>> GetPagedLogs(int page, int pageSize, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default);
        /// <summary>Filtered report exported as CSV (details truncated for readability)</summary>
        Task<string> ExportCsv(string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default);
        Task<AuditLogDto> GetLogById(long id, CancellationToken cancellationToken = default);
    }
}
