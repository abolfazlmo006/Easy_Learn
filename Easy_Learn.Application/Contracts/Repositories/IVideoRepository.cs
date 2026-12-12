using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IVideoRepository : IGenericRepository<VideoEntity>
    {
        new Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<VideosDto>> GetVideosByCourse(int CourseId, CancellationToken cancellationToken = default);
        Task<List<VideoEntity>> GetVideosByAdmin(CancellationToken cancellationToken = default);
        Task Verify(int Id, CancellationToken cancellationToken = default);
    }
}
