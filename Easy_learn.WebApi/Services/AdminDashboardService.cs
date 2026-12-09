using Easy_Learn.Data;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Admin dashboard statistics with aggregate queries on DbContext.
    /// </summary>
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly Easy_LearnDbContext _context;

        public AdminDashboardService(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardDto> GetDashboardAsync()
        {
            var today = DateTime.UtcNow.Date;
            var start = today.AddDays(-6);

            var dto = new AdminDashboardDto
            {
                UserCount = await _context.Users.CountAsync(),
                TeacherCount = await _context.Teachers.CountAsync(),
                AdminCount = await (
                    from ur in _context.UserRoles
                    join r in _context.Roles on ur.RoleId equals r.Id
                    where r.Name == "Admin"
                    select ur).CountAsync(),

                CourseCount = await _context.Courses.CountAsync(),
                PendingCourseCount = await _context.Courses.CountAsync(c => c.Status != CourseStatus.Approved),

                VideoCount = await _context.Videos.CountAsync(),
                PendingVideoCount = await _context.Videos.CountAsync(v => !v.IsSuccess),

                CommentCount = await _context.Comments.CountAsync(),
                PendingCommentCount = await _context.Comments.CountAsync(c => !c.IsSuccess),

                OrderCount = await _context.Orders.CountAsync(),
                PaidOrderCount = await _context.Orders.CountAsync(o => o.FinalPrice),
                TotalRevenue = await _context.Orders
                    .Where(o => o.FinalPrice)
                    .Select(o => (decimal?)o.TotalPrice)
                    .SumAsync() ?? 0,

                TeacherRequestCount = await _context.RequestForTeachers.CountAsync(),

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
                        FinalPrice = o.FinalPrice
                    })
                    .ToListAsync(),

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
                    .ToListAsync()
            };

            var sales = await _context.Orders
                .AsNoTracking()
                .Where(o => o.FinalPrice && o.BuyTime != null && o.BuyTime >= start)
                .GroupBy(o => o.BuyTime!.Value.Date)
                .Select(g => new { Date = g.Key, Amount = g.Sum(x => (decimal)x.TotalPrice) })
                .ToListAsync();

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
