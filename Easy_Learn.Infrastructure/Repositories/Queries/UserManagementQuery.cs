using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.Infrastructure.Repositories.Queries
{
    /// <summary>
    /// Admin user-management list query. Lives in the persistence layer so the
    /// service never touches the DbContext.
    /// </summary>
    public class UserManagementQuery : IUserManagementQuery
    {
        private readonly Easy_LearnDbContext _context;

        public UserManagementQuery(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status, CancellationToken cancellationToken = default)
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

            var total = await query.CountAsync(cancellationToken);

            var users = await query
                .OrderBy(u => u.UserName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            // Roles of the users on this page in one query
            var userIds = users.Select(u => u.Id).ToList();
            var roleMap = await (from ur in _context.UserRoles
                                 join r in _context.Roles on ur.RoleId equals r.Id
                                 where userIds.Contains(ur.UserId)
                                 select new { ur.UserId, r.Name })
                                .ToListAsync(cancellationToken);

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
    }
}
