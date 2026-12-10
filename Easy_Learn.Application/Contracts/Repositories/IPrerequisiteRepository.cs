namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IPrerequisiteRepository : IGenericRepository<PrerequisiteEntity>
    {
        Task<List<string>> GetPrerequisiteForCourse(int courseId, CancellationToken cancellationToken = default);
        Task DeleteByCourse(int courseId, CancellationToken cancellationToken = default);
    }
}
