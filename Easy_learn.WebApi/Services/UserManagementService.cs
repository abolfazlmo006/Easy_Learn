using Easy_learn.WebApi.DTOs.UserDto;
using Easy_learn.WebApi.Services.Base;
using Easy_Learn.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// مدیریت کاربران توسط ادمین — جدا از IUserService تا مسئولیت‌ها قاطی نشوند.
    /// </summary>
    public class UserManagementService : IUserManagementService
    {
        private readonly UserManager<UserEntity> _userManager;
        private readonly Easy_LearnDbContext _context;
        private readonly IMapper _mapper;
        private readonly IAuditService _auditService;
        private readonly Serilog.ILogger _logger = Log.ForContext<UserManagementService>();

        public UserManagementService(UserManager<UserEntity> userManager, Easy_LearnDbContext context, IMapper mapper, IAuditService auditService)
        {
            _userManager = userManager;
            _context = context;
            _mapper = mapper;
            _auditService = auditService;
        }

        public async Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            // شروع با کاربران + نقش‌هایشان در یک کوئری (بدون N+1)
            var query = _userManager.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(u =>
                    u.UserName.Contains(search) ||
                    u.Full_Name.Contains(search) ||
                    u.Email.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = status switch
                {
                    "confirmed" => query.Where(u => u.EmailConfirmed),
                    "unconfirmed" => query.Where(u => !u.EmailConfirmed),
                    _ => query
                };
            }

            if (!string.IsNullOrWhiteSpace(role) && role != "all")
            {
                // فیلتر نقش: کاربرانی که این نقش را دارند (join با UserRoles)
                var normalized = role.ToUpper();
                var roleUserIds = _context.UserRoles
                    .Where(ur => _context.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == normalized))
                    .Select(ur => ur.UserId);

                query = query.Where(u => roleUserIds.Contains(u.Id));
            }

            var total = await query.CountAsync();

            var users = await query
                .OrderBy(u => u.UserName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // نقش‌های کاربران همین صفحه در یک کوئری
            var userIds = users.Select(u => u.Id).ToList();
            var roleMap = await (from ur in _context.UserRoles
                                 join r in _context.Roles on ur.RoleId equals r.Id
                                 where userIds.Contains(ur.UserId)
                                 select new { ur.UserId, r.Name })
                                .ToListAsync();

            var items = users.Select(u => new GetUserDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Full_Name = u.Full_Name,
                Email = u.Email,
                Age = u.Age,
                EmailConfirmed = u.EmailConfirmed,
                // همه‌ی نقش‌ها — مهم‌ترین نقش جلو (Admin > Teacher > User)
                Roles = roleMap
                    .Where(x => x.UserId == u.Id)
                    .Select(x => x.Name)
                    .OrderByDescending(n => n == "Admin")
                    .ThenByDescending(n => n == "Teacher")
                    .ThenBy(n => n)
                    .ToList()
            }).ToList();

            return new PagedDto<GetUserDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<Response> ToggleEmailConfirm(string userId, string adminUserName)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            // ادمین حق ندارد تایید ایمیل خودش را تغییر دهد تا از دسترسی محروم نشود
            if (user.UserName == adminUserName)
            {
                response.Message = "امکان تغییر وضعیت تایید ایمیل حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                return response;
            }

            user.EmailConfirmed = !user.EmailConfirmed;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(e => e.Description).ToList();
                response.Message = "عملیات تغییر وضعیت تایید ایمیل با شکست مواجه شد";
                response.SuccessFul = false;
                await _auditService.LogAsync(adminUserName, "User-ConfirmToggle-Failed", $"{user.UserName}: {response.Message}");
                return response;
            }

            response.Message = user.EmailConfirmed
                ? $"تایید ایمیل کاربر {user.UserName} انجام شد"
                : $"تایید ایمیل کاربر {user.UserName} لغو شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-ConfirmToggle", response.Message);
            return response;
        }

        public async Task<Response> Delete(string userId, string adminUserName)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            // ادمین حق ندارد خودش را حذف کند
            if (user.UserName == adminUserName)
            {
                response.Message = "امکان حذف حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                return response;
            }

            // حساب ادمین (seed شده) قابل حذف نیست
            if (user.UserName == "@AbolfazlAdmin")
            {
                response.Message = "حساب مدیر اصلی قابل حذف نیست";
                response.SuccessFul = false;
                await _auditService.LogAsync(adminUserName, "User-Delete-Failed", "تلاش برای حذف حساب مدیر اصلی");
                return response;
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(e => e.Description).ToList();
                response.Message = "عملیات حذف کاربر با شکست مواجه شد";
                response.SuccessFul = false;
                await _auditService.LogAsync(adminUserName, "User-Delete-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}");
                return response;
            }

            response.Message = $"کاربر {user.UserName} با موفقیت حذف شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-Delete", response.Message);
            return response;
        }
    }
}
