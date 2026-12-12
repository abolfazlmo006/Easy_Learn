namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICategoryRepository : IGenericRepository<CategoryEntity>
    {
        new Task Delete(int Id, CancellationToken cancellationToken = default);
    }
}
