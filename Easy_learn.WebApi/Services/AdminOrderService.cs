using Easy_Learn.Data;
using Easy_learn.WebApi.Contracts.Services;
using Easy_learn.WebApi.DTOs.AdminDto;
using Easy_learn.WebApi.Services.Base;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Order reporting for the admin panel.
    /// </summary>
    public class AdminOrderService : IAdminOrderService
    {
        private readonly Easy_LearnDbContext _context;

        public AdminOrderService(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<PagedDto<AdminOrderListDto>> GetPaged(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Orders.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(o =>
                    o.User.UserName.Contains(search) ||
                    o.User.Full_Name.Contains(search));
            }

            if (status == "paid")
            {
                query = query.Where(o => o.Finaly);
            }
            else if (status == "pending")
            {
                query = query.Where(o => !o.Finaly);
            }

            if (fromDate.HasValue)
            {
                query = query.Where(o => o.BuyTime >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                var end = toDate.Value.Date.AddDays(1);
                query = query.Where(o => o.BuyTime < end);
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(o => o.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new AdminOrderListDto
                {
                    Id = o.Id,
                    UserName = o.User.UserName,
                    FullName = o.User.Full_Name,
                    TotalPrice = o.Total_Price,
                    BuyTime = o.BuyTime,
                    Finaly = o.Finaly,
                    ItemCount = o.OrderDetails.Count
                })
                .ToListAsync();

            return new PagedDto<AdminOrderListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<AdminOrderDetailDto> GetById(int id)
        {
            return await _context.Orders
                .AsNoTracking()
                .Where(o => o.Id == id)
                .Select(o => new AdminOrderDetailDto
                {
                    Id = o.Id,
                    UserName = o.User.UserName,
                    FullName = o.User.Full_Name,
                    Email = o.User.Email,
                    TotalPrice = o.Total_Price,
                    BuyTime = o.BuyTime,
                    Finaly = o.Finaly,
                    Items = o.OrderDetails.Select(d => new AdminOrderItemDto
                    {
                        CourseId = d.CourseId,
                        CourseName = d.Course.Name,
                        TeacherName = d.Course.Teacher != null ? d.Course.Teacher.User.Full_Name : "-",
                        Price = d.Course.Price,
                        Image = d.Course.Image
                    }).ToList()
                })
                .FirstOrDefaultAsync();
        }
    }
}
