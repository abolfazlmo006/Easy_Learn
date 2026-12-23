using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class VideoRepository : GenericRepository<VideoEntity>, IVideoRepository
    {
        private readonly Easy_LearnDbContext _context;
        public VideoRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public new async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _context.Videos.Where(x => x.Id == Id).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<List<VideoEntity>> GetVideosByAdmin(CancellationToken cancellationToken = default)
        {
            var videos = await _context.Videos.AsNoTracking().Where(x => !x.IsSuccess && !x.Course.IsDeleted).ToListAsync(cancellationToken);
            return videos;
        }

        public async Task<List<VideosDto>> GetVideosByCourse(int CourseId, bool includePending = false, CancellationToken cancellationToken = default)
        {
            var videos = await _context.Videos.AsNoTracking()
                .Where(x => x.CourseId == CourseId && (includePending || x.IsSuccess))
                .Select(v => new VideosDto()
                {
                    Id = v.Id,
                    VideoAddress = v.VideoAddress,
                    VideoTitle = v.VideoTitle,
                    IsSuccess = v.IsSuccess
                }).ToListAsync(cancellationToken);
            return videos;
        }

        public async Task Verify(int Id, CancellationToken cancellationToken = default)
        {
            var video = await GetById(Id, cancellationToken);
            video.IsSuccess = true;
        }
    }
}
