 using Easy_Learn.Application.DTOs.VideoDto;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace Easy_learn.WebApi.Services
{
    public class VideoService : IVideoService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly TimeProvider _timeProvider;
        public VideoService(IUnitOfWork unitOfWork, IMapper mapper, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _timeProvider = timeProvider;
        }

        public async Task<Response> Add(CreateVideoDto dto , int CourseId, CancellationToken cancellationToken = default)
        {
            var response = new Response();

            var course = await _unitOfWork.Course.GetById(CourseId, cancellationToken: cancellationToken);
            course.UpdateTime = _timeProvider.GetUtcNow().UtcDateTime;
            await _unitOfWork.Course.Update(course, cancellationToken: cancellationToken);

            var video = _mapper.Map<VideoEntity>(dto);
            video.CourseId = CourseId;
            await _unitOfWork.Video.Add(video, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            

            response.Message = "عملیات افزودن ویدیو با موفقیت انجام شد و بعد از بررسی ویدیو توسط ادمین قرار میگیرد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            var video = await _unitOfWork.Video.GetById(Id, cancellationToken: cancellationToken);

            var course = await _unitOfWork.Course.GetById(video.CourseId, cancellationToken: cancellationToken);
            course.UpdateTime = _timeProvider.GetUtcNow().UtcDateTime;
            await _unitOfWork.Course.Update(course, cancellationToken: cancellationToken);

            await _unitOfWork.Video.Delete(Id, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        }

        public async Task<List<VideosDto>> GetByAdmin(CancellationToken cancellationToken = default)
        {
            var videos = await _unitOfWork.Video.GetVideosByAdmin(cancellationToken: cancellationToken);
            // Read direction: explicit projection, never an entity -> DTO AutoMapper map.
            return videos
                .Select(v => new VideosDto { Id = v.Id, VideoAddress = v.VideoAddress, VideoTitle = v.VideoTitle })
                .ToList();
        }

        public async Task<List<VideosDto>> GetByCourse(int CourseId, CancellationToken cancellationToken = default)
        {
            var videos = await _unitOfWork.Video.GetVideosByCourse(CourseId, cancellationToken: cancellationToken);
            return videos
                .Select(v => new VideosDto { Id = v.Id, VideoAddress = v.VideoAddress, VideoTitle = v.VideoTitle })
                .ToList();
        }

        public async Task<Response> Update(CreateVideoDto dto, int Id, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var video = await _unitOfWork.Video.GetById(Id, cancellationToken: cancellationToken);
            

            if (video == null)
            {
                response.Message = "ویدیوی وجود ندارد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            var course = await _unitOfWork.Course.GetById(video.CourseId, cancellationToken: cancellationToken);
            course.UpdateTime = _timeProvider.GetUtcNow().UtcDateTime;
            await _unitOfWork.Course.Update(course, cancellationToken: cancellationToken);

            _mapper.Map(dto, video);
            await _unitOfWork.Video.Update(video, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);


            response.Message = "عملیات ویرایش ویدیو با موفقیت انجام شد و بعد از بررسی ویدیو توسط ادمین قرار میگیرد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Verify(int Id, CancellationToken cancellationToken = default)
        {
            await _unitOfWork.Video.Verify(Id, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        }
    }
}
