using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Application.Services
{
    public class VideoService : IVideoService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;
        public VideoService(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUser currentUser, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<Response> Add(CreateVideoDto dto, int CourseId, CancellationToken cancellationToken = default)
        {
            var response = new Response();

            var course = await _unitOfWork.Course.GetById(CourseId, cancellationToken: cancellationToken);
            if (course == null)
            {
                return NotFound(response, "دوره یافت نشد");
            }

            if (!await CanManageCourseAsync(course, cancellationToken))
            {
                return Forbidden(response);
            }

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

        public async Task<Response> Delete(int Id, CancellationToken cancellationToken = default)
        {
            var response = new Response();

            var video = await _unitOfWork.Video.GetById(Id, cancellationToken: cancellationToken);
            if (video == null)
            {
                return NotFound(response, "ویدیوی وجود ندارد");
            }

            var course = await _unitOfWork.Course.GetById(video.CourseId, cancellationToken: cancellationToken);
            if (course == null)
            {
                return NotFound(response, "دوره یافت نشد");
            }

            if (!await CanManageCourseAsync(course, cancellationToken))
            {
                return Forbidden(response);
            }

            course.UpdateTime = _timeProvider.GetUtcNow().UtcDateTime;
            await _unitOfWork.Course.Update(course, cancellationToken: cancellationToken);

            await _unitOfWork.Video.Delete(Id, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.Message = "حذف ویدیو با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<List<VideosDto>> GetByAdmin(CancellationToken cancellationToken = default)
        {
            var videos = await _unitOfWork.Video.GetVideosByAdmin(cancellationToken: cancellationToken);
            // Read direction: explicit projection, never an entity -> DTO AutoMapper map.
            return videos
                .Select(v => new VideosDto { Id = v.Id, VideoAddress = v.VideoAddress, VideoTitle = v.VideoTitle })
                .ToList();
        }

        public async Task<List<VideosDto>> GetByCourse(int CourseId, bool includePending = false, CancellationToken cancellationToken = default)
        {
            var videos = await _unitOfWork.Video.GetVideosByCourse(CourseId, includePending, cancellationToken: cancellationToken);
            return videos
                .Select(v => new VideosDto { Id = v.Id, VideoAddress = v.VideoAddress, VideoTitle = v.VideoTitle, IsSuccess = v.IsSuccess })
                .ToList();
        }

        public async Task<Response> Update(CreateVideoDto dto, int Id, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var video = await _unitOfWork.Video.GetById(Id, cancellationToken: cancellationToken);


            if (video == null)
            {
                return NotFound(response, "ویدیوی وجود ندارد");
            }

            var course = await _unitOfWork.Course.GetById(video.CourseId, cancellationToken: cancellationToken);
            if (course == null)
            {
                return NotFound(response, "دوره یافت نشد");
            }

            if (!await CanManageCourseAsync(course, cancellationToken))
            {
                return Forbidden(response);
            }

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

        /// <summary>
        /// Admins may manage every course; a teacher only the courses they own.
        /// The teacher id is resolved from the authenticated caller exactly like
        /// <see cref="CourseService.Update"/>, so a missing user fails closed.
        /// </summary>
        private async Task<bool> CanManageCourseAsync(CourseEntity course, CancellationToken cancellationToken)
        {
            if (_currentUser.IsInRole(RoleNames.Admin))
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(_currentUser.UserName))
            {
                return false;
            }

            var teacherId = await _unitOfWork.User.GetWithIncludeId(
                _currentUser.UserName!, "Teacher", cancellationToken: cancellationToken);
            return teacherId is not null and not 0 && teacherId == course.TeacherId;
        }

        private static Response NotFound(Response response, string message)
        {
            response.Message = message;
            response.SuccessFul = false;
            response.ErrorType = ResponseErrorType.NotFound;
            return response;
        }

        private static Response Forbidden(Response response)
        {
            response.Message = "شما اجازه مدیریت ویدیوهای این دوره را ندارید";
            response.SuccessFul = false;
            response.ErrorType = ResponseErrorType.Forbidden;
            return response;
        }
    }
}
