namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICategoryRepository : IGenericRepository<CategoryEntity>
    {
        Task Delete(int Id, CancellationToken cancellationToken = default);
    }
}
