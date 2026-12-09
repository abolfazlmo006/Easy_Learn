using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Easy_Learn.Application.DTOs.AnswerQuestionDto.Validators;

namespace Easy_learn.WebApi.Services
{
    public class AnswerQuestionService : IAnswerQuestionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly UserManager<UserEntity> _userManager;
        private readonly ICurrentUser _currentUser;
        public AnswerQuestionService(IUnitOfWork unitOfWork, UserManager<UserEntity> userManager, IMapper mapper, ICurrentUser currentUser)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _mapper = mapper;
            _currentUser = currentUser;
        }

        public async Task<Response> Add(CreateAnswerQuestionDto dto, string userName)
        {
            var response = new Response();
            var validator = new CreateAnswerQuestionDtoValidator();
            var validationresult = await validator.ValidateAsync(dto);
            if (!validationresult.IsValid)
            {
                response.errors = validationresult.Errors.Select(x => x.ErrorMessage).ToList();
                response.Message = "عملیات ثبت پاسخ سوال با خطا مواجه شد";
                response.SuccessFul = false;
                return response;
            }
            var user = await _userManager.FindByNameAsync(userName);
            if (user == null)
            {
                response.SuccessFul = false;
                response.Message = "عملیات ثبت پاسخ سوال با خطا مواجه شد";
                return response;
            }

            var answerQuestion = _mapper.Map<AnswerQuestionEntity>(dto);
            answerQuestion.UserId = user.Id;
            answerQuestion.CreatedTime = DateTime.Now;
            var builderQuestion = await _unitOfWork.QuestionCourse.GetById(dto.QuestionCourseId);
            await _unitOfWork.AnswerQuestion.Add(answerQuestion);
            if (builderQuestion.UserId != user.Id)
            {
                await _unitOfWork.Notification.Add(new NotificationEntity()
                {
                    UserId = builderQuestion.UserId,
                    DateTime = DateTime.Now,
                    Title = "پاسخ جدیدی برای سوال شما آمده است",
                    Message = $"کاربر '{user.Full_Name}' برای سوال '<a href=\"/Question/{builderQuestion.Id}\">{builderQuestion.Title}</a>' پاسخ داده است"
                });
            }
            await _unitOfWork.SaveChangesAsync();
            response.SuccessFul = true;
            response.Message = "عملیات ثبت پاسخ سوال با موفقیت انجام شد";
            return response;
        }

        public async Task<Response> Delete(int Id)
        {
            var response = new Response();
            var answer = await _unitOfWork.AnswerQuestion.GetById(Id);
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
            await _unitOfWork.AnswerQuestion.Delete(Id);
            response.Message = "عملیات حذف پاسخ سوال با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task<List<GetAnswerQuestionListDto>> GetAnswersForUser(string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);
            var answers = await _unitOfWork.AnswerQuestion.GetForUser(user.Id);
            return answers;
        }

        public async Task<Response> Update(UpdateAnswerQuestionDto dto)
        {
            var response = new Response();
            var validator = new UpdateAnswerQuestionDtoValidator();
            var validationresult = await validator.ValidateAsync(dto);
            if (!validationresult.IsValid)
            {
                response.errors = validationresult.Errors.Select(e => e.ErrorMessage).ToList();
                response.Message = "عملیات ویرایش پاسخ سوال با شکست مواجه شد";
                response.SuccessFul = false;
                return response;
            }
            var answer = await _unitOfWork.AnswerQuestion.GetById(dto.Id);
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
            await _unitOfWork.AnswerQuestion.Update(answer);
            await _unitOfWork.SaveChangesAsync();

            response.Message = "عملیات ویرایش پاسخ سوال با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
