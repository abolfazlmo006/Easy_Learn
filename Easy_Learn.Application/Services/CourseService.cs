namespace Easy_Learn.Application.Services
{
    public class CourseService : ICourseService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;
        public CourseService(IUnitOfWork unitOfWork, IMapper mapper, IUserAccountManager userManager, ICurrentUser currentUser, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<Response> Add(CreateCourseDto dto, string UserName, bool canChangeStatus = false, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var map = _mapper.Map<CourseEntity>(dto);
            // Moderation state is server-controlled: non-admins always start pending
            // admin review; admins may set the initial status from the admin create form.
            map.Status = canChangeStatus
                ? CourseStatusExtensions.FromString(dto.Status, CourseStatus.Pending)
                : CourseStatus.Pending;
            var TeacherId = await _unitOfWork.User.GetWithIncludeId(UserName, "Teacher", cancellationToken: cancellationToken);
            if (TeacherId == 0 || TeacherId == null)
            {
                response.Message = "عملیات با شکست مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }
            map.TeacherId = (int)TeacherId;
            map.CreateTime = _timeProvider.GetUtcNow().UtcDateTime;
            map.UpdateTime = _timeProvider.GetUtcNow().UtcDateTime;
            await _unitOfWork.Course.Add(map, cancellationToken: cancellationToken);

            // Prerequisites reference the generated course id, so the insert has to be
            // committed before they can be staged. This is the one documented split save.
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            if (dto.Prerequisite is { Count: > 0 })
            {
                await _unitOfWork.Prerequisite.AddRange(
                    dto.Prerequisite.Select(item => new PrerequisiteEntity
                    {
                        CourseId = map.Id,
                        Name = item
                    }),
                    cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }
            response.Message = "عملیات ایجاد دوره با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Buy(int CourseId, string UserName, CancellationToken cancellationToken = default)
        {
            await _unitOfWork.CourseEntityUserEntity.Add(new CourseEntityUserEntity()
            {
                CourseId = CourseId,
                UserId = (await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken)).Id
            }, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        }

        public async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _unitOfWork.Course.Delete(Id, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        }

        public async Task<CourseDetailDto?> Get(int Id, string? UserName, CancellationToken cancellationToken = default)
        {
            var course = await _unitOfWork.Course.Get(Id, cancellationToken: cancellationToken);
            if (course == null)
            {
                return null;
            }
            if (UserName != null)
            {
                var user = await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken);
                course.IsStudent = await _unitOfWork.User.IsStudent(user.Id, Id, cancellationToken: cancellationToken);
            }
            course.Videos = await _unitOfWork.Video.GetVideosByCourse(Id, cancellationToken: cancellationToken);
            course.Prerequisites = await _unitOfWork.Prerequisite.GetPrerequisiteForCourse(Id, cancellationToken: cancellationToken);

            return course;
        }

        public async Task<PagedDto<CourseListDto>> GetAll(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var courses = await _unitOfWork.Course.GetList(page, pageSize, cancellationToken: cancellationToken);
            return courses;
        }

        public async Task<List<CourseDetailDto>> GetByAdmin(CancellationToken cancellationToken = default)
        {
            var courses = await _unitOfWork.Course.GetByAdmin(cancellationToken: cancellationToken);

            return courses;
        }

        public async Task<PagedDto<CourseListDto>> GetByCategory(int CategoryId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var courses = await _unitOfWork.Course.GetCourseByCategory(CategoryId, page, pageSize, cancellationToken: cancellationToken);
            return courses;
        }

        /// <summary>
        /// Courses with advanced filters + paging - passed through to the Repository.
        /// </summary>
        public async Task<(List<CourseListDto> Items, int Total)> GetFiltered(
            int page, int pageSize, string search, int? categoryId,
            string level, string priceType, string sort, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Course.GetFiltered(page, pageSize, search, categoryId, level, priceType, sort, cancellationToken: cancellationToken);
        }

        public async Task<TeacherCoursePageDto> GetByTeacher(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var teacherid = await _unitOfWork.User.GetWithIncludeId(UserName, "Teacher", cancellationToken: cancellationToken);
            var courses = await _unitOfWork.Course.GetCourseByTeacher((int)teacherid, page, pageSize, cancellationToken: cancellationToken);

            return courses;
        }

        public async Task<PagedDto<CourseListDto>> GetByUser(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken);
            var courses = await _unitOfWork.Course.GetCourseByUser(user.Id, page, pageSize, cancellationToken: cancellationToken);

            return courses;
        }

        public async Task<Response> Update(UpdateCourseDto dto, int Id, bool canChangeStatus, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var course = await _unitOfWork.Course.GetById(Id, cancellationToken: cancellationToken);
            if (course == null)
            {
                response.Message = "دوره یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }
            // Admins may edit any course; a teacher may only edit their own.
            if (!canChangeStatus)
            {
                var teacherId = string.IsNullOrWhiteSpace(_currentUser.UserName)
                    ? null
                    : await _unitOfWork.User.GetWithIncludeId(_currentUser.UserName!, "Teacher", cancellationToken: cancellationToken);
                if (teacherId is null or 0 || teacherId != course.TeacherId)
                {
                    response.Message = "شما اجازه ویرایش این دوره را ندارید";
                    response.SuccessFul = false;
                    response.ErrorType = ResponseErrorType.Forbidden;
                    return response;
                }
            }
            // One write strategy: the editable fields come from the UpdateCourseDto map
            // (Price is kept when omitted and Status is ignored there).
            _mapper.Map(dto, course);
            course.UpdateTime = _timeProvider.GetUtcNow().UtcDateTime;
            // Non-admins cannot change moderation state; admins may transition it
            // from the admin edit form. Invalid values keep the stored status.
            if (canChangeStatus)
            {
                course.Status = CourseStatusExtensions.FromString(dto.Status, course.Status);
            }

            await _unitOfWork.Course.Update(course, cancellationToken: cancellationToken);

            await _unitOfWork.Prerequisite.DeleteByCourse(Id, cancellationToken: cancellationToken);

            if (dto.Prerequisite is { Count: > 0 })
            {
                await _unitOfWork.Prerequisite.AddRange(
                    dto.Prerequisite.Select(item => new PrerequisiteEntity
                    {
                        CourseId = Id,
                        Name = item
                    }),
                    cancellationToken: cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            response.Message = "عملیات ویرایش دوره با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Verify(int CourseId, CancellationToken cancellationToken = default)
        {
            await _unitOfWork.Course.Verify(CourseId, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        }
    }
}
