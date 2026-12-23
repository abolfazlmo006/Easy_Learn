using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.Infrastructure.Repositories.Queries
{
    /// <summary>
    /// Aggregate reads for the admin dashboard. Lives in the persistence layer
    /// so the dashboard service stays free of DbContext.
    /// </summary>
    public class AdminDashboardQuery : IAdminDashboardQuery
    {
        private readonly Easy_LearnDbContext _context;

        public AdminDashboardQuery(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
        {
            var today = DateTime.UtcNow.Date;
            var start = today.AddDays(-6);

            var dto = new AdminDashboardDto
            {
                UserCount = await _context.Users.CountAsync(cancellationToken),
                TeacherCount = await _context.Teachers.CountAsync(cancellationToken),
                AdminCount = await (
                    from ur in _context.UserRoles
                    join r in _context.Roles on ur.RoleId equals r.Id
                    where r.Name == "Admin"
                    select ur).CountAsync(cancellationToken),

                CourseCount = await _context.Courses.CountAsync(cancellationToken),
                PendingCourseCount = await _context.Courses.CountAsync(c => c.Status != CourseStatus.Approved, cancellationToken),

                VideoCount = await _context.Videos.CountAsync(v => !v.Course.IsDeleted, cancellationToken),
                PendingVideoCount = await _context.Videos.CountAsync(v => !v.IsSuccess && !v.Course.IsDeleted, cancellationToken),

                CommentCount = await _context.Comments.CountAsync(cancellationToken),
                PendingCommentCount = await _context.Comments.CountAsync(c => !c.IsSuccess, cancellationToken),

                OrderCount = await _context.Orders.CountAsync(cancellationToken),
                PaidOrderCount = await _context.Orders.CountAsync(o => o.IsPaid, cancellationToken),
                TotalRevenue = await _context.Orders
                    .Where(o => o.IsPaid)
                    .Select(o => (decimal?)o.TotalPrice)
                    .SumAsync(cancellationToken) ?? 0,

                TeacherRequestCount = await _context.RequestForTeachers.CountAsync(cancellationToken),

                RecentOrders = await _context.Orders
                    .AsNoTracking()
                    .OrderByDescending(o => o.Id)
                    .Take(6)
                    .Select(o => new AdminRecentOrderDto
                    {
                        Id = o.Id,
                        UserName = o.User.UserName,
                        TotalPrice = o.TotalPrice,
                        BuyTime = o.BuyTime,
                        IsPaid = o.IsPaid
                    })
                    .ToListAsync(cancellationToken),

                RecentUsers = await _context.Users
                    .AsNoTracking()
                    .OrderBy(u => u.UserName)
                    .Take(6)
                    .Select(u => new AdminRecentUserDto
                    {
                        Id = u.Id,
                        FullName = u.Full_Name,
                        UserName = u.UserName,
                        Email = u.Email
                    })
                    .ToListAsync(cancellationToken)
            };

            var sales = await _context.Orders
                .AsNoTracking()
                .Where(o => o.IsPaid && o.BuyTime != null && o.BuyTime >= start)
                .GroupBy(o => o.BuyTime!.Value.Date)
                .Select(g => new { Date = g.Key, Amount = g.Sum(x => (decimal)x.TotalPrice) })
                .ToListAsync(cancellationToken);

            dto.SalesLast7Days = Enumerable.Range(0, 7)
                .Select(i =>
                {
                    var date = start.AddDays(i);
                    var amount = sales.FirstOrDefault(s => s.Date == date)?.Amount ?? 0m;
                    return new AdminSalesPointDto { Date = date, Amount = amount };
                })
                .ToList();

            return dto;
        }
    }
}
