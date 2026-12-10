using System.Linq.Expressions;
using System.Text;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Domain.Entities;

namespace Easy_learn.WebApi.Services.Repositories
{
    /// <summary>
    /// Audit log persistence and reporting queries. Kept in the repository layer
    /// so <see cref="Services.AuditService"/> contains only orchestration.
    /// Reads project to <see cref="AuditLogDto"/> explicitly - the entity never
    /// leaves the repository.
    /// </summary>
    public class AuditLogRepository : IAuditLogRepository
    {
        private static readonly Expression<Func<AuditLogEntity, AuditLogDto>> AuditLogProjection = l => new AuditLogDto
        {
            Id = l.Id,
            UserName = l.UserName,
            Action = l.Action,
            Description = l.Description,
            IpAddress = l.IpAddress,
            DateTime = l.DateTime,
            Details = l.Details
        };

        private readonly Easy_LearnDbContext _context;

        public AuditLogRepository(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public Task Add(AuditLogEntity entity, CancellationToken cancellationToken = default)
        {
            _context.AuditLogs.Add(entity);
            return Task.CompletedTask;
        }

        public async Task<List<AuditLogDto>> GetLogs(int limit = 200, CancellationToken cancellationToken = default)
        {
            return await _context.AuditLogs
                .AsNoTracking()
                .OrderByDescending(l => l.DateTime)
                .Take(limit)
                .Select(AuditLogProjection)
                .ToListAsync(cancellationToken);
        }

        public async Task<PagedDto<AuditLogDto>> GetPagedLogs(int page, int pageSize, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var query = BuildFilteredQuery(type, user, rangeDays, search);

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(l => l.DateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(AuditLogProjection)
                .ToListAsync(cancellationToken);

            return new PagedDto<AuditLogDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<AuditLogDto> GetLogById(long id, CancellationToken cancellationToken = default)
        {
            return await _context.AuditLogs
                .AsNoTracking()
                .Where(l => l.Id == id)
                .Select(AuditLogProjection)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<AuditLogDto>> GetFilteredLogs(int limit, string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default)
        {
            return await BuildFilteredQuery(type, user, rangeDays, search)
                .OrderByDescending(l => l.DateTime)
                .Take(limit)
                .Select(AuditLogProjection)
                .ToListAsync(cancellationToken);
        }

        public async Task<string> ExportCsv(string type, string user, int rangeDays, string search, CancellationToken cancellationToken = default)
        {
            var rows = await BuildFilteredQuery(type, user, rangeDays, search)
                .OrderByDescending(l => l.DateTime)
                .Take(10000)
                .Select(AuditLogProjection)
                .ToListAsync(cancellationToken);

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
