using Easy_Learn.Application.DTOs.AnswerQuestionDto;

namespace Easy_Learn.Application.Services
{
    public class AnswerQuestionService : IAnswerQuestionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;
        public AnswerQuestionService(IUnitOfWork unitOfWork, IUserAccountManager userManager, IMapper mapper, ICurrentUser currentUser, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _mapper = mapper;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
        }

        public async Task<Response> Add(CreateAnswerQuestionDto dto, string userName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            if (user == null)
            {
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Unauthorized;
                response.Message = "عملیات ثبت پاسخ سوال با خطا مواجه شد";
                return response;
            }

            var answerQuestion = _mapper.Map<AnswerQuestionEntity>(dto);
            answerQuestion.UserId = user.Id;
            answerQuestion.CreatedTime = _timeProvider.GetUtcNow().UtcDateTime;
            var builderQuestion = await _unitOfWork.QuestionCourse.GetById(dto.QuestionCourseId, cancellationToken: cancellationToken);
            await _unitOfWork.AnswerQuestion.Add(answerQuestion, cancellationToken: cancellationToken);
            if (builderQuestion.UserId != user.Id)
            {
                await _unitOfWork.Notification.Add(new NotificationEntity()
                {
                    UserId = builderQuestion.UserId,
                    DateTime = _timeProvider.GetUtcNow().UtcDateTime,
                    Title = "پاسخ جدیدی برای سوال شما آمده است",
                    Message = $"کاربر '{user.Full_Name}' برای سوال '<a href=\"/Question/{builderQuestion.Id}\">{builderQuestion.Title}</a>' پاسخ داده است"
                }, cancellationToken: cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            response.SuccessFul = true;
            response.Message = "عملیات ثبت پاسخ سوال با موفقیت انجام شد";
            return response;
        }

        public async Task<Response> Delete(int Id, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var answer = await _unitOfWork.AnswerQuestion.GetById(Id, cancellationToken: cancellationToken);
            if (answer == null)
            {
                response.Message = "پاسخ یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }
            // Fail closed: a missing user-id claim must never make an ownership comparison pass.
            var userId = _currentUser.UserId;
            if (!_currentUser.IsInRole(RoleNames.Admin) && (userId is null || answer.UserId != userId))
            {
                response.Message = "شما اجازه حذف این پاسخ را ندارید";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }
            await _unitOfWork.AnswerQuestion.Delete(Id, cancellationToken: cancellationToken);
            response.Message = "عملیات حذف پاسخ سوال با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<List<GetAnswerQuestionListDto>> GetAnswersForUser(string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var answers = await _unitOfWork.AnswerQuestion.GetForUser(user.Id, cancellationToken: cancellationToken);
            return answers;
        }

        public async Task<Response> Update(UpdateAnswerQuestionDto dto, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var answer = await _unitOfWork.AnswerQuestion.GetById(dto.Id, cancellationToken: cancellationToken);
            if (answer == null)
            {
                response.Message = "پاسخ یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }
            // Fail closed: a missing user-id claim must never make an ownership comparison pass.
            var userId = _currentUser.UserId;
            if (!_currentUser.IsInRole(RoleNames.Admin) && (userId is null || answer.UserId != userId))
            {
                response.Message = "شما اجازه ویرایش این پاسخ را ندارید";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }
            answer.Description = dto.Description;
            await _unitOfWork.AnswerQuestion.Update(answer, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.Message = "عملیات ویرایش پاسخ سوال با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
