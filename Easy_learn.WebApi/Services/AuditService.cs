using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Text;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Audit service - records important user actions and unknown errors for the admin report.
    /// </summary>
    public interface IAuditService
    {
        Task LogAsync(string userName, string action, string description = null, string ipAddress = null);
        /// <summary>Record an error with technical details (stack trace or HTTP request)</summary>
        Task LogErrorAsync(string source, string description, string details, string userName = null, string ipAddress = null);
        Task<List<AuditLogEntity>> GetLogs(int limit = 200);
        /// <summary>Report with filters: action type, user, day range and text search</summary>
        Task<List<AuditLogEntity>> GetFilteredLogs(int limit, string type, string user, int rangeDays, string search);
        /// <summary>Paged report with the same filters</summary>
        Task<PagedDto<AuditLogEntity>> GetPagedLogs(int page, int pageSize, string type, string user, int rangeDays, string search);
        /// <summary>Filtered report exported as CSV (details truncated for readability)</summary>
        Task<string> ExportCsv(string type, string user, int rangeDays, string search);
        Task<AuditLogEntity> GetLogById(long id);
    }

    public class AuditService : IAuditService
    {
        private readonly Easy_LearnDbContext _context;
        private readonly Serilog.ILogger _logger = Log.ForContext<AuditService>();

        public AuditService(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task LogAsync(string userName, string action, string description = null, string ipAddress = null)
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
                _context.AuditLogs.Add(entry);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Logging errors must not break the user's main operation
                _logger.Error(ex, "Audit log failed for {User} {Action}", userName, action);
            }
        }

        public async Task LogErrorAsync(string source, string description, string details, string userName = null, string ipAddress = null)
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
                _context.AuditLogs.Add(entry);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Audit error-log failed for {Source}", source);
            }
        }

        public async Task<List<AuditLogEntity>> GetLogs(int limit = 200)
        {
            return await _context.AuditLogs
                .AsNoTracking()
                .OrderByDescending(l => l.DateTime)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<PagedDto<AuditLogEntity>> GetPagedLogs(int page, int pageSize, string type, string user, int rangeDays, string search)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var query = _context.AuditLogs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = type switch
                {
                    "errors" => query.Where(l => l.Action.StartsWith("Error[")),
                    "failed" => query.Where(l => l.Action.Contains("Failed")),
                    "login" => query.Where(l => l.Action == "Login" || l.Action == "Login-Failed"),
                    "register" => query.Where(l => l.Action == "Register" || l.Action == "Register-Failed"),
                    "password" => query.Where(l => l.Action.StartsWith("ChangePassword")
                                              || l.Action.StartsWith("ResetPassword")
                                              || l.Action.StartsWith("ForgotPassword")),
                    _ => query
                };
            }

            if (!string.IsNullOrWhiteSpace(user))
                query = query.Where(l => l.UserName.Contains(user));

            if (rangeDays > 0)
            {
                var from = rangeDays == 1 ? DateTime.UtcNow.Date : DateTime.UtcNow.AddDays(-rangeDays);
                query = query.Where(l => l.DateTime >= from);
            }

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(l => l.Description.Contains(search) || l.Details.Contains(search));

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(l => l.DateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedDto<AuditLogEntity>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<AuditLogEntity> GetLogById(long id)
        {
            return await _context.AuditLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task<List<AuditLogEntity>> GetFilteredLogs(int limit, string type, string user, int rangeDays, string search)
        {
            return await BuildFilteredQuery(type, user, rangeDays, search)
                .OrderByDescending(l => l.DateTime)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<string> ExportCsv(string type, string user, int rangeDays, string search)
        {
            var rows = await BuildFilteredQuery(type, user, rangeDays, search)
                .OrderByDescending(l => l.DateTime)
                .Take(10000)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Id,DateTimeUtc,UserName,Action,Description,IpAddress,Details");
            foreach (var log in rows)
            {
                sb.Append(log.Id).Append(',')
                  .Append(log.DateTime.ToString("yyyy-MM-dd HH:mm:ss")).Append(',')
                  .Append(CsvField(log.UserName)).Append(',')
                  .Append(CsvField(log.Action)).Append(',')
                  .Append(CsvField(log.Description)).Append(',')
                  .Append(CsvField(log.IpAddress)).Append(',')
                  .AppendLine(CsvField(Truncate(log.Details, 300)));
            }

            return sb.ToString();
        }

        private IQueryable<AuditLogEntity> BuildFilteredQuery(string type, string user, int rangeDays, string search)
        {
            var query = _context.AuditLogs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = type switch
                {
                    "errors" => query.Where(l => l.Action.StartsWith("Error[")),
                    "failed" => query.Where(l => l.Action.Contains("Failed")),
                    "login" => query.Where(l => l.Action == "Login" || l.Action == "Login-Failed"),
                    "register" => query.Where(l => l.Action == "Register" || l.Action == "Register-Failed"),
                    "password" => query.Where(l => l.Action.StartsWith("ChangePassword")
                                              || l.Action.StartsWith("ResetPassword")
                                              || l.Action.StartsWith("ForgotPassword")),
                    _ => query
                };
            }

            if (!string.IsNullOrWhiteSpace(user))
                query = query.Where(l => l.UserName.Contains(user));

            if (rangeDays > 0)
            {
                // 1 = today only; larger = the last N days
                var from = rangeDays == 1 ? DateTime.UtcNow.Date : DateTime.UtcNow.AddDays(-rangeDays);
                query = query.Where(l => l.DateTime >= from);
            }

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(l => l.Description.Contains(search) || l.Details.Contains(search));

            return query;
        }

        private static string CsvField(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }

            return value;
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max)
            {
                return value ?? "";
            }

            return value.Substring(0, max) + "…";
        }
    }
}
