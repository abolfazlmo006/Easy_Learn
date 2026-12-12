namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IGenericRepository<TEntity> where TEntity : class
    {
        Task<List<TEntity>> GetAll(CancellationToken cancellationToken = default);
        Task<TEntity> GetById(int id, CancellationToken cancellationToken = default);
        Task<TEntity> Add(TEntity entity, CancellationToken cancellationToken = default);
        /// <summary>Stages a set of entities in one call; the UnitOfWork commits them.</summary>
        Task AddRange(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
        Task Update(TEntity entity, CancellationToken cancellationToken = default);
        Task Delete(int id, CancellationToken cancellationToken = default);

    }
}
