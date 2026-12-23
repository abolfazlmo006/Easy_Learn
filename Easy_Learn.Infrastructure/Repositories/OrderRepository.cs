using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class OrderRepository : GenericRepository<OrderEntity>, IOrderRepository
    {
        private readonly Easy_LearnDbContext _context;
        private readonly TimeProvider _timeProvider;
        public OrderRepository(Easy_LearnDbContext context, TimeProvider timeProvider) : base(context)
        {
            _context = context;
            _timeProvider = timeProvider;
        }

        public async Task<OrderEntity> Buy(string UserName, CancellationToken cancellationToken = default)
        {
            var order = await GetLastOrderByUser(UserName, cancellationToken: cancellationToken);
            order.IsPaid = true;
            order.BuyTime = _timeProvider.GetUtcNow().UtcDateTime;
            await Update(order, cancellationToken);
            return order;
        }

        public async Task<OrderEntity> GetLastOrderByUser(string UserName, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders.Include(o => o.OrderDetails).FirstOrDefaultAsync(o => o.User.UserName == UserName && !o.IsPaid, cancellationToken);

            if (order == null)
            {
                return null;
            }
            return order;
        }

        public async Task<GetOrderDetailDto> GetLastOrderByUserWithIncloude(string UserName, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders.AsNoTracking().Where(o => !o.IsPaid && o.User.UserName == UserName).Select(o => new GetOrderDetailDto()
            {
                Id = o.Id,
                FinalyTime = o.BuyTime,
                TotalPrice = o.TotalPrice,
                CourseListDtos = o.OrderDetails.Select(od => new CourseListDto()
                {
                    Id = od.Id,
                    Name = od.Course.Name,
                    Price = od.Course.Price,
                    Image = od.Course.Image,
                    IsFree = od.Course.IsFree,
                    IsSuccess = od.Course.Status == CourseStatus.Approved,
                    Length_Course = od.Course.Length,
                    Teacher_Name = od.Course.Teacher.User.Full_Name
                }).ToList()
            }).FirstOrDefaultAsync(cancellationToken);

            return order;
        }

        public async Task<List<GetOrderDetailDto>> GetOrderByUserWithDetail(int OrderId, string UserName, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders.AsNoTracking().IgnoreQueryFilters().Where(o => o.Id == OrderId && o.User.UserName == UserName).Select(o => new GetOrderDetailDto()
            {
                Id = o.Id,
                FinalyTime = o.BuyTime,
                TotalPrice = o.TotalPrice,
                CourseListDtos = o.OrderDetails.Select(od => new CourseListDto()
                {
                    Id = od.Id,
                    Name = od.Course.Name,
                    Price = od.Course.Price,
                    IsFree = od.Course.IsFree,
                    IsSuccess = od.Course.Status == CourseStatus.Approved,
                    Length_Course = od.Course.Length,
                    Teacher_Name = od.Course.Teacher.User.Full_Name
                }).ToList()
            }).ToListAsync(cancellationToken);

            return order;
        }

        public async Task<PagedDto<GetOrderListDto>> GetOrdersByUser(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);

            var query = _context.Orders.AsNoTracking().Where(o => o.User.UserName == UserName);

            var total = await query.CountAsync(cancellationToken);

            var orders = await query.OrderBy(o => o.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(o => new GetOrderListDto()
            {
                BuyTime = o.BuyTime,
                Id = o.Id,
                Count_Course = o.OrderDetails.Count,
                IsPaid = o.IsPaid,
                TotalPrice = o.TotalPrice
            }).ToListAsync(cancellationToken);

            return Paging.ToPage(orders, page, pageSize, total);
        }

        public async Task<PagedDto<AdminOrderListDto>> GetAdminPaged(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var query = BuildAdminQuery(search, status, fromDate, toDate);

            var total = await query.CountAsync(cancellationToken);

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
                    IsPaid = o.IsPaid,
                    ItemCount = o.OrderDetails.Count
                })
                .ToListAsync(cancellationToken);

            return new PagedDto<AdminOrderListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<List<AdminOrderListDto>> GetAdminList(
            string search, string status, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
        {
            return await BuildAdminQuery(search, status, fromDate, toDate)
                .OrderByDescending(o => o.Id)
                .Select(o => new AdminOrderListDto
                {
                    Id = o.Id,
                    UserName = o.User.UserName,
                    FullName = o.User.Full_Name,
                    TotalPrice = o.TotalPrice,
                    BuyTime = o.BuyTime,
                    IsPaid = o.IsPaid,
                    ItemCount = o.OrderDetails.Count
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<AdminOrderDetailDto> GetAdminDetail(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Orders
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(o => o.Id == id)
                .Select(o => new AdminOrderDetailDto
                {
                    Id = o.Id,
                    UserName = o.User.UserName,
                    FullName = o.User.Full_Name,
                    Email = o.User.Email,
                    TotalPrice = o.TotalPrice,
                    BuyTime = o.BuyTime,
                    IsPaid = o.IsPaid,
                    Items = o.OrderDetails.Select(d => new AdminOrderItemDto
                    {
                        CourseId = d.CourseId,
                        CourseName = d.Course.Name,
                        TeacherName = d.Course.Teacher != null ? d.Course.Teacher.User.Full_Name : "-",
                        Price = d.Course.Price,
                        Image = d.Course.Image
                    }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        private IQueryable<OrderEntity> BuildAdminQuery(string search, string status, DateTime? fromDate, DateTime? toDate)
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
                query = query.Where(o => o.IsPaid);
            }
            else if (status == "pending")
            {
                query = query.Where(o => !o.IsPaid);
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
    }
}
