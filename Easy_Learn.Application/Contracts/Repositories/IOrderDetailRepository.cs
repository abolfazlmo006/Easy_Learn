namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IOrderDetailRepository : IGenericRepository<OrderDetailEntity>
    {
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<int>> GetCourseId(int orderId, CancellationToken cancellationToken = default);
    }
}
