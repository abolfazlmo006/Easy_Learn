using Easy_Learn.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// سرویس لاگ کاربری (Audit) — ثبت عملیات مهم کاربران و خطاهای ناشناخته برای گزارش ادمین.
    /// </summary>
    public interface IAuditService
    {
        Task LogAsync(string userName, string action, string description = null, string ipAddress = null);
        /// <summary>ثبت خطا با جزییات فنی (stack trace یا درخواست HTTP)</summary>
        Task LogErrorAsync(string source, string description, string details, string userName = null, string ipAddress = null);
        Task<List<AuditLogEntity>> GetLogs(int limit = 200);
        /// <summary>گزارش با فیلتر: نوع عملیات، کاربر، بازه روز و جستجوی متنی</summary>
        Task<List<AuditLogEntity>> GetFilteredLogs(int limit, string type, string user, int rangeDays, string search);
        /// <summary>گزارش صفحه‌بندی‌شده با همان فیلترها</summary>
        Task<PagedDto<AuditLogEntity>> GetPagedLogs(int page, int pageSize, string type, string user, int rangeDays, string search);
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
                    // ستون‌ها در دیتابیس NOT NULL هستند — null ها به پیش‌فرض تبدیل می‌شوند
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
                // خطای لاگ‌گیری نباید عملیات اصلی کاربر را بشکند
                _logger.Error(ex, "Audit log failed for {User} {Action}", userName, action);
            }
        }

        public async Task LogErrorAsync(string source, string description, string details, string userName = null, string ipAddress = null)
        {
            try
            {
                // برای خوانایی در جدول: [UI] یا [API] پیشوند action است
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
                // 1 = فقط امروز؛ بزرگ‌تر = N روز اخیر
                var from = rangeDays == 1 ? DateTime.UtcNow.Date : DateTime.UtcNow.AddDays(-rangeDays);
                query = query.Where(l => l.DateTime >= from);
            }

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(l => l.Description.Contains(search) || l.Details.Contains(search));

            return await query
                .OrderByDescending(l => l.DateTime)
                .Take(limit)
                .ToListAsync();
        }
    }
}
