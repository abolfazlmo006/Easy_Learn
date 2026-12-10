namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IUserRepository 
    {
        Task<int?> GetWithIncludeId(string username, string include, CancellationToken cancellationToken = default);
        Task<bool> IsStudent(string userId , int courseId, CancellationToken cancellationToken = default);
    }
}
