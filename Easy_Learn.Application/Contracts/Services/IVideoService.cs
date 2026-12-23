using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IVideoService
    {
        Task<List<VideosDto>> GetByCourse(int CourseId, bool includePending = false, CancellationToken cancellationToken = default);
        Task<Response> Delete(int Id, CancellationToken cancellationToken = default);
        Task<Response> Add(CreateVideoDto dto, int CourseId, CancellationToken cancellationToken = default);
        Task<Response> Update(CreateVideoDto dto, int Id, CancellationToken cancellationToken = default);
        Task<List<VideosDto>> GetByAdmin(CancellationToken cancellationToken = default);
        Task Verify(int Id, CancellationToken cancellationToken = default);
    }
}
