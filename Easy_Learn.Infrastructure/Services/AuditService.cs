using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Domain.Entities;
using Serilog;

namespace Easy_Learn.Infrastructure.Services
{
    /// <summary>
    /// Audit service - records important user actions and unknown errors for the admin report.
    /// Persistence is delegated to <see cref="Easy_Learn.Application.Contracts.Repositories.IAuditLogRepository"/>
    /// through the unit of work.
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

    public class AuditService : IAuditService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly Serilog.ILogger _logger = Log.ForContext<AuditService>();

        public AuditService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task LogAsync(string userName, string action, string description = null, string ipAddress = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var entry = new AuditLogEntity
                {
                    UserName = userName ?? "Anonymous",
                    Action = action,
                    // Columns are NOT NULL in the database - nulls are converted to defaults
                    Description = description ?? "-",
                    IpAddress = ipAddress ?? "-",
                    Details = "-",
                    DateTime = DateTime.UtcNow
                };
                await _unitOfWork.AuditLog.Add(entry, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                // Logging errors must not break the user's main operation
                _logger.Error(ex, "Audit log failed for {User} {Action}", userName, action);
            }
        }

        public async Task LogErrorAsync(string source, string description, string details, string userName = null, string ipAddress = null, CancellationToken cancellationToken = default)
        {
            try
            {
                // For readability in the table, the action is prefixed with [UI] or [API]
                var entry = new AuditLogEntity
                {
                    UserName = userName ?? "Anonymous",
                    Action = $"Error[{source}]",
                    Description = description ?? "-",
                    IpAddress = ipAddress ?? "-",
                    Details = details ?? "-",
                    DateTime = DateTime.UtcNow
                };
                await _unitOfWork.AuditLog.Add(entry, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Audit error-log failed for {Source}", source);
            }
        }

        public Task<List<AuditLogDto>> GetLogs(int limit = 200, CancellationToken cancellationToken = default)
            => _unitOfWork.AuditLog.GetLogs(limit, cancellationToken: cancellationToken);

        public Task<PagedDto<AuditLogDto>> GetPagedLogs(int page, int pageSize, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default)
            => _unitOfWork.AuditLog.GetPagedLogs(page, pageSize, type, user, rangeDays, search, cancellationToken: cancellationToken);

        public Task<AuditLogDto> GetLogById(long id, CancellationToken cancellationToken = default)
            => _unitOfWork.AuditLog.GetLogById(id, cancellationToken: cancellationToken);

        public Task<List<AuditLogDto>> GetFilteredLogs(int limit, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default)
            => _unitOfWork.AuditLog.GetFilteredLogs(limit, type, user, rangeDays, search, cancellationToken: cancellationToken);

        public Task<string> ExportCsv(string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default)
            => _unitOfWork.AuditLog.ExportCsv(type, user, rangeDays, search, cancellationToken: cancellationToken);
    }
}
