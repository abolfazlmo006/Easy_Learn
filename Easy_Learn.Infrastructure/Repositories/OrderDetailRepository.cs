namespace Easy_Learn.Infrastructure.Repositories
{
    public class OrderDetailRepository : GenericRepository<OrderDetailEntity>, IOrderDetailRepository
    {
        private readonly Easy_LearnDbContext _context;
        public OrderDetailRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public new async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            var orderDetail = await _context.OrderDetails.Include(o => o.Order).SingleOrDefaultAsync(o => o.Id == Id, cancellationToken);
            if (orderDetail == null)
            {
                return;
            }

            // The course may be soft-deleted, which the global query filter hides.
            // The order line deliberately survives (OrderDetail -> Course is Restrict),
            // so look it up without the filter and still guard against a missing row.
            var course = await _context.Courses
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == orderDetail.CourseId, cancellationToken);

            if (course != null)
            {
                orderDetail.Order.TotalPrice -= course.Price;

                _context.Orders.Update(orderDetail.Order);
            }

            await _context.OrderDetails.Where(o => o.Id == Id).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<List<int>> GetCourseId(int orderId, CancellationToken cancellationToken = default)
        {
            var ids = await _context.OrderDetails.AsNoTracking().Where(o => o.OrderId == orderId).Select(o => o.CourseId).ToListAsync(cancellationToken);

            return ids;
        }
    }
}
