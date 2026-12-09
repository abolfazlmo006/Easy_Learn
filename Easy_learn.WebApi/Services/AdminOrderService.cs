using Easy_Learn.Data;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;
using Microsoft.EntityFrameworkCore;
using System.Text;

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

            var query = BuildQuery(search, status, fromDate, toDate);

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
                    TotalPrice = o.TotalPrice,
                    BuyTime = o.BuyTime,
                    FinalPrice = o.FinalPrice,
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

        public async Task<string> ExportCsv(string search, string status, DateTime? fromDate, DateTime? toDate)
        {
            var rows = await BuildQuery(search, status, fromDate, toDate)
                .OrderByDescending(o => o.Id)
                .Select(o => new
                {
                    o.Id,
                    o.User.UserName,
                    o.User.Full_Name,
                    ItemCount = o.OrderDetails.Count,
                    o.TotalPrice,
                    o.BuyTime,
                    o.FinalPrice
                })
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Id,UserName,FullName,ItemCount,TotalPrice,BuyTime,Status");
            foreach (var r in rows)
            {
                sb.Append(r.Id).Append(',')
                  .Append(CsvField(r.UserName)).Append(',')
                  .Append(CsvField(r.Full_Name)).Append(',')
                  .Append(r.ItemCount).Append(',')
                  .Append(r.TotalPrice).Append(',')
                  .Append(r.BuyTime?.ToString("yyyy-MM-dd HH:mm") ?? "").Append(',')
                  .AppendLine(r.FinalPrice ? "Paid" : "Pending");
            }

            return sb.ToString();
        }

        private IQueryable<OrderEntity> BuildQuery(string search, string status, DateTime? fromDate, DateTime? toDate)
        {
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
                query = query.Where(o => o.FinalPrice);
            }
            else if (status == "pending")
            {
                query = query.Where(o => !o.FinalPrice);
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
                    TotalPrice = o.TotalPrice,
                    BuyTime = o.BuyTime,
                    FinalPrice = o.FinalPrice,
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
