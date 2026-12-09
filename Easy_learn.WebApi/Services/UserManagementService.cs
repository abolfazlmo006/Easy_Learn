using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Application.Common;
using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Admin user management - separate from IUserService to keep responsibilities apart.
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

            // Start with users + their roles in one query (no N+1)
            // Admin screen: include soft-deleted users so they stay auditable/manageable.
            var query = _context.Users.IgnoreQueryFilters().AsNoTracking();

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
                // Role filter: users that have this role (join with UserRoles)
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

            // Roles of the users on this page in one query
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
                IsDeleted = u.IsDeleted,
                IsLocked = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
                // All roles - most important role first (Admin > Teacher > User)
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

            // An admin may not change their own email confirmation and lose access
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
                response.ErrorType = result.ToResponseErrorType();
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

            // An admin may not delete themselves
            if (user.UserName == adminUserName)
            {
                response.Message = "امکان حذف حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                return response;
            }

            // The (seeded) admin account cannot be deleted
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
                response.ErrorType = result.ToResponseErrorType();
                await _auditService.LogAsync(adminUserName, "User-Delete-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}");
                return response;
            }

            response.Message = $"کاربر {user.UserName} با موفقیت حذف شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-Delete", response.Message);
            return response;
        }

        private static readonly string[] AllowedRoles = { "User", "Teacher", "Admin" };

        public async Task<GetUserDetailDto> GetById(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return null;
            }

            var roles = await _userManager.GetRolesAsync(user);
            return new GetUserDetailDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Full_Name = user.Full_Name,
                Email = user.Email,
                Age = user.Age,
                EmailConfirmed = user.EmailConfirmed,
                IsLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow,
                LockoutEnd = user.LockoutEnd,
                Roles = roles
                    .OrderByDescending(n => n == "Admin")
                    .ThenByDescending(n => n == "Teacher")
                    .ThenBy(n => n)
                    .ToList()
            };
        }

        public async Task<Response> UpdateRoles(UpdateUserRolesDto dto, string adminUserName)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            if (user.UserName == adminUserName)
            {
                response.Message = "امکان تغییر نقش حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                return response;
            }

            if (user.UserName == "@AbolfazlAdmin")
            {
                response.Message = "نقش حساب مدیر اصلی قابل تغییر نیست";
                response.SuccessFul = false;
                return response;
            }

            var requested = (dto.Roles ?? new List<string>())
                .Where(r => AllowedRoles.Contains(r))
                .Distinct()
                .ToList();

            // The User role is the base for accessing the user area
            if (!requested.Contains("User"))
            {
                requested.Insert(0, "User");
            }

            var current = await _userManager.GetRolesAsync(user);
            var toAdd = requested.Except(current).ToList();
            var toRemove = current.Except(requested).ToList();

            // Removing the teacher role is only allowed when the user has no courses
            if (toRemove.Contains("Teacher"))
            {
                var teacher = await _context.Teachers
                    .AsNoTracking()
                    .Include(t => t.Courses)
                    .FirstOrDefaultAsync(t => t.UserId == user.Id);
                if (teacher?.Courses != null && teacher.Courses.Any())
                {
                    response.Message = "این کاربر دوره دارد؛ ابتدا دوره‌ها را منتقل یا حذف کنید";
                    response.SuccessFul = false;
                    return response;
                }
            }

            // Adding the teacher role requires a Teacher profile
            if (toAdd.Contains("Teacher"))
            {
                var hasProfile = await _context.Teachers.AnyAsync(t => t.UserId == user.Id);
                if (!hasProfile)
                {
                    _context.Teachers.Add(new TeacherEntity { UserId = user.Id });
                    await _context.SaveChangesAsync();
                }
            }

            if (toAdd.Any())
            {
                var addResult = await _userManager.AddToRolesAsync(user, toAdd);
                if (!addResult.Succeeded)
                {
                    response.errors = addResult.Errors.Select(e => e.Description).ToList();
                    response.Message = "افزودن نقش با شکست مواجه شد";
                    response.SuccessFul = false;
                    response.ErrorType = addResult.ToResponseErrorType();
                    await _auditService.LogAsync(adminUserName, "User-RolesUpdate-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}");
                    return response;
                }
            }

            if (toRemove.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, toRemove);
                if (!removeResult.Succeeded)
                {
                    response.errors = removeResult.Errors.Select(e => e.Description).ToList();
                    response.Message = "حذف نقش با شکست مواجه شد";
                    response.SuccessFul = false;
                    response.ErrorType = removeResult.ToResponseErrorType();
                    await _auditService.LogAsync(adminUserName, "User-RolesUpdate-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}");
                    return response;
                }
            }

            response.Message = $"نقش‌های کاربر {user.UserName} به‌روزرسانی شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-RolesUpdate", $"{user.UserName}: {string.Join(", ", requested)}");
            return response;
        }

        public async Task<Response> ToggleLock(string userId, string adminUserName)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            if (user.UserName == adminUserName)
            {
                response.Message = "امکان قفل‌کردن حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                return response;
            }

            if (user.UserName == "@AbolfazlAdmin")
            {
                response.Message = "حساب مدیر اصلی قابل قفل‌کردن نیست";
                response.SuccessFul = false;
                return response;
            }

            var isLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
            IdentityResult result;
            if (isLocked)
            {
                result = await _userManager.SetLockoutEndDateAsync(user, null);
                response.Message = $"قفل حساب {user.UserName} باز شد";
            }
            else
            {
                user.LockoutEnabled = true;
                result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    result = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
                }
                response.Message = $"حساب {user.UserName} قفل شد";
            }

            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(e => e.Description).ToList();
                response.Message = "عملیات تغییر وضعیت قفل حساب با شکست مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = result.ToResponseErrorType();
                await _auditService.LogAsync(adminUserName, "User-LockToggle-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}");
                return response;
            }

            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-LockToggle", response.Message);
            return response;
        }
    }
}
