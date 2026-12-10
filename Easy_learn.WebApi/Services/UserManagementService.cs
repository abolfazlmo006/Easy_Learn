using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Application.Common;
using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Serilog;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Admin user management - separate from IUserService to keep responsibilities apart.
    /// </summary>
    public class UserManagementService : IUserManagementService
    {
        private readonly UserManager<UserEntity> _userManager;
        private readonly IUserManagementQuery _query;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IAuditService _auditService;
        private readonly Serilog.ILogger _logger = Log.ForContext<UserManagementService>();

        public UserManagementService(
            UserManager<UserEntity> userManager,
            IUserManagementQuery query,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IAuditService auditService)
        {
            _userManager = userManager;
            _query = query;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _auditService = auditService;
        }

        public Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status, CancellationToken cancellationToken = default)
            => _query.GetPaged(page, pageSize, search, role, status, cancellationToken: cancellationToken);

        public async Task<Response> ToggleEmailConfirm(string userId, string adminUserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            // An admin may not change their own email confirmation and lose access
            if (user.UserName == adminUserName)
            {
                response.Message = "امکان تغییر وضعیت تایید ایمیل حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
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
                await _auditService.LogAsync(adminUserName, "User-ConfirmToggle-Failed", $"{user.UserName}: {response.Message}", cancellationToken: cancellationToken);
                return response;
            }

            response.Message = user.EmailConfirmed
                ? $"تایید ایمیل کاربر {user.UserName} انجام شد"
                : $"تایید ایمیل کاربر {user.UserName} لغو شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-ConfirmToggle", response.Message, cancellationToken: cancellationToken);
            return response;
        }

        public async Task<Response> Delete(string userId, string adminUserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            // An admin may not delete themselves
            if (user.UserName == adminUserName)
            {
                response.Message = "امکان حذف حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }

            // The (seeded) admin account cannot be deleted
            if (user.UserName == "@AbolfazlAdmin")
            {
                response.Message = "حساب مدیر اصلی قابل حذف نیست";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                await _auditService.LogAsync(adminUserName, "User-Delete-Failed", "تلاش برای حذف حساب مدیر اصلی", cancellationToken: cancellationToken);
                return response;
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                response.errors = result.Errors.Select(e => e.Description).ToList();
                response.Message = "عملیات حذف کاربر با شکست مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = result.ToResponseErrorType();
                await _auditService.LogAsync(adminUserName, "User-Delete-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}", cancellationToken: cancellationToken);
                return response;
            }

            response.Message = $"کاربر {user.UserName} با موفقیت حذف شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-Delete", response.Message, cancellationToken: cancellationToken);
            return response;
        }

        private static readonly string[] AllowedRoles = { "User", "Teacher", "Admin" };

        public async Task<GetUserDetailDto> GetById(string userId, CancellationToken cancellationToken = default)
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

        public async Task<Response> UpdateRoles(UpdateUserRolesDto dto, string adminUserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            if (user.UserName == adminUserName)
            {
                response.Message = "امکان تغییر نقش حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }

            if (user.UserName == "@AbolfazlAdmin")
            {
                response.Message = "نقش حساب مدیر اصلی قابل تغییر نیست";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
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
                var teacher = await _unitOfWork.Teacher.GetByUserIdWithCourses(user.Id, cancellationToken: cancellationToken);
                if (teacher?.Courses != null && teacher.Courses.Any())
                {
                    response.Message = "این کاربر دوره دارد؛ ابتدا دوره‌ها را منتقل یا حذف کنید";
                    response.SuccessFul = false;
                    response.ErrorType = ResponseErrorType.Conflict;
                    return response;
                }
            }

            // Adding the teacher role requires a Teacher profile
            if (toAdd.Contains("Teacher"))
            {
                var hasProfile = await _unitOfWork.Teacher.AnyByUserId(user.Id, cancellationToken: cancellationToken);
                if (!hasProfile)
                {
                    await _unitOfWork.Teacher.Add(new TeacherEntity { UserId = user.Id }, cancellationToken: cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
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
                    await _auditService.LogAsync(adminUserName, "User-RolesUpdate-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}", cancellationToken: cancellationToken);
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
                    await _auditService.LogAsync(adminUserName, "User-RolesUpdate-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}", cancellationToken: cancellationToken);
                    return response;
                }
            }

            response.Message = $"نقش‌های کاربر {user.UserName} به‌روزرسانی شد";
            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-RolesUpdate", $"{user.UserName}: {string.Join(", ", requested)}", cancellationToken: cancellationToken);
            return response;
        }

        public async Task<Response> ToggleLock(string userId, string adminUserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            if (user.UserName == adminUserName)
            {
                response.Message = "امکان قفل‌کردن حساب خودتان وجود ندارد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }

            if (user.UserName == "@AbolfazlAdmin")
            {
                response.Message = "حساب مدیر اصلی قابل قفل‌کردن نیست";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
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
                await _auditService.LogAsync(adminUserName, "User-LockToggle-Failed", $"{user.UserName}: {string.Join(" | ", response.errors)}", cancellationToken: cancellationToken);
                return response;
            }

            response.SuccessFul = true;
            await _auditService.LogAsync(adminUserName, "User-LockToggle", response.Message, cancellationToken: cancellationToken);
            return response;
        }
    }
}
