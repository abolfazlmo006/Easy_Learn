using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Application.Common;
using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Read side of admin user management. The filtered list itself is a
    /// persistence query (<see cref="IUserManagementQuery"/>); detail lookup
    /// goes through Identity.
    /// </summary>
    public class UserQueryService : IUserQueryService
    {
        private readonly IUserAccountManager _userManager;
        private readonly IUserManagementQuery _query;

        public UserQueryService(IUserAccountManager userManager, IUserManagementQuery query)
        {
            _userManager = userManager;
            _query = query;
        }

        public Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status, CancellationToken cancellationToken = default)
            => _query.GetPaged(page, pageSize, search, role, status, cancellationToken: cancellationToken);

        public async Task<GetUserDetailDto> GetById(string userId, CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByIdAsync(userId, cancellationToken);
            if (user == null)
            {
                return null;
            }

            var roles = await _userManager.GetRolesAsync(user, cancellationToken);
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
    }
}
