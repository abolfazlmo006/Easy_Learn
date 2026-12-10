namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IFavoriteRepository : IGenericRepository<FavoriteEntity>
    {
        Task<List<string>> GetByUser(string userId, CancellationToken cancellationToken = default);
        Task Delete(string userId , int courseId, CancellationToken cancellationToken = default);
    }
}
