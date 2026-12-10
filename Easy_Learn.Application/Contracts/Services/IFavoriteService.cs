namespace Easy_Learn.Application.Contracts.Services
{
    public interface IFavoriteService
    {
        Task<Response> Add(int courseId , string userName, CancellationToken cancellationToken = default);
        Task<List<string>> GetByUser(string userName, CancellationToken cancellationToken = default);
        Task Delete(int courseId, string userName, CancellationToken cancellationToken = default);
    }
}
