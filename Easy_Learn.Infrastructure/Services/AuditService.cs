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
    public class AuditService : IAuditService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly Serilog.ILogger _logger = Log.ForContext<AuditService>();

        // Must match AuditLogEntityConfiguration: Details and Description are 4000.
        private const int MaxDetailsLength = 4000;
        private const int MaxDescriptionLength = 4000;

        private static string Truncate(string? value, int maxLength) =>
            string.IsNullOrEmpty(value) ? "-"
            : value.Length <= maxLength ? value
            : value[..maxLength];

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
                    Description = Truncate(description, MaxDescriptionLength),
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
                    Description = Truncate(description, MaxDescriptionLength),
                    IpAddress = ipAddress ?? "-",
                    Details = Truncate(details, MaxDetailsLength),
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
