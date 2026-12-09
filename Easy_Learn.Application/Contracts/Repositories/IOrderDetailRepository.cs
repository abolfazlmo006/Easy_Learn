namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IOrderDetailRepository : IGenericRepository<OrderDetailEntity>
    {
        Task Delete(int Id);
        Task<List<int>> GetCourseId(int orderId);
    }
}
