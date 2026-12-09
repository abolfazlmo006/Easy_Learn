using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IVideoService
    {
        Task<List<VideosDto>> GetByCourse(int CourseId);
        Task Delete(int Id);
        Task<Response> Add(CreateVideoDto dto , int CourseId);
        Task<Response> Update(CreateVideoDto dto , int Id);
        Task<List<VideosDto>> GetByAdmin();
        Task Verify(int Id);
    }
}
