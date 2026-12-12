namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IOrderDetailRepository : IGenericRepository<OrderDetailEntity>
    {
        new Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<int>> GetCourseId(int orderId, CancellationToken cancellationToken = default);
    }
}
