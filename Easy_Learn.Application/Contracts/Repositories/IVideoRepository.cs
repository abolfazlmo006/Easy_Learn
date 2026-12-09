using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IVideoRepository : IGenericRepository<VideoEntity>
    {
        Task Delete(int Id);
        Task<List<VideosDto>> GetVideosByCourse(int CourseId);
        Task<List<VideoEntity>> GetVideosByAdmin();
        Task Verify(int Id);
    }
}
