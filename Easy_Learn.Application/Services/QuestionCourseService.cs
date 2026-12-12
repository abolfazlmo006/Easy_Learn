using Easy_Learn.Application.DTOs.QuestionCourseDto;

namespace Easy_Learn.Application.Services
{
    public class QuestionCourseService : IQuestionCourseService
    {
        private IUnitOfWork _unitOfWork;
        private IMapper _mapper;
        private IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;
        public QuestionCourseService(IUnitOfWork unitOfWork, IMapper mapper, IUserAccountManager userManager, ICurrentUser currentUser, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<Response> Add(CreateQuestionCourseDto dto, string userName, CancellationToken cancellationToken = default)
        {
            var response = new Response();

            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            if (user == null)
            {
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Unauthorized;
                response.Message = "افزودن سوال با شکست مواجه شد";
                return response;
            }
            var map = _mapper.Map<QuestionCourseEntity>(dto);
            map.UserId = user.Id;
            map.CreatedTime = _timeProvider.GetUtcNow().UtcDateTime;

            await _unitOfWork.QuestionCourse.Add(map, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.SuccessFul = true;
            response.Message = "افزودن سوال با موفقیت انجام شد";
            return response;
        }

        public async Task Delete(int Id, string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var question = await _unitOfWork.QuestionCourse.GetById(Id, cancellationToken: cancellationToken);
            var role = await _userManager.IsInRoleAsync(user, "Admin", cancellationToken);
            if (question.UserId == user.Id || role)
            {
                await _unitOfWork.QuestionCourse.Delete(Id, cancellationToken: cancellationToken);
            }
        }

        public async Task<GetQuestionCourseDetailDto> GetQuestionDetail(int QuestionId, CancellationToken cancellationToken = default)
        {
            var question = await _unitOfWork.QuestionCourse.GetQuestionCourseDetail(QuestionId, cancellationToken: cancellationToken);
            if (question == null)
            {
                return null;
            }

            question.AnswerQuestions = await _unitOfWork.AnswerQuestion.GetForQuestion(question.Id, cancellationToken: cancellationToken);
            return question;
        }

        public async Task<PagedDto<GetQuestionCourseListDto>> GetQuestionsForCourse(int CourseId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var questions = await _unitOfWork.QuestionCourse.GetQuestionCourseList(CourseId, page, pageSize, cancellationToken: cancellationToken);
            return questions;
        }

        public async Task<List<GetQuestionCourseListDto>> GetQuestionsForUser(string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var question = await _unitOfWork.QuestionCourse.GetQuestionCourseListForUser(user.Id, cancellationToken: cancellationToken);
            return question;
        }

        public async Task<Response> Update(UpdateQuestionCourseDto dto, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var question = await _unitOfWork.QuestionCourse.GetById(dto.Id, cancellationToken: cancellationToken);
            if (question == null)
            {
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                response.Message = "ویرایش سوال با شکست مواجه شد";
                return response;
            }

            // Same ownership rule as Delete: the author may edit, admins may edit any.
            // The question stores the Identity user id, so the caller's id is compared
            // directly; a token without one fails closed.
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId))
            {
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Unauthorized;
                response.Message = "ویرایش سوال با شکست مواجه شد";
                return response;
            }

            if (question.UserId != userId && !_currentUser.IsInRole(RoleNames.Admin))
            {
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                response.Message = "شما اجازه ویرایش این سوال را ندارید";
                return response;
            }

            question.Description = dto.Description;
            question.Title = dto.Title;
            await _unitOfWork.QuestionCourse.Update(question, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.SuccessFul = true;
            response.Message = "ویرایش سوال با موفقیت انجام شد";
            return response;
        }
    }
}
