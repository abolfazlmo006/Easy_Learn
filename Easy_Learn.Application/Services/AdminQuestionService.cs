using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Moderation of course questions and answers for the admin panel.
    /// </summary>
    public class AdminQuestionService : IAdminQuestionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;

        public AdminQuestionService(IUnitOfWork unitOfWork, IAuditService auditService)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
        }

        public Task<PagedDto<AdminQuestionListDto>> GetPaged(int page, int pageSize, string search, CancellationToken cancellationToken = default)
            => _unitOfWork.QuestionCourse.GetPagedForAdmin(page, pageSize, search, cancellationToken: cancellationToken);

        public async Task<Response> DeleteQuestion(int id, string adminUserName, CancellationToken cancellationToken = default)
        {
            var question = await _unitOfWork.QuestionCourse.GetById(id, cancellationToken: cancellationToken);

            if (question == null)
            {
                return new Response { SuccessFul = false, ErrorType = ResponseErrorType.NotFound, Message = "پرسشی با این مشخصات یافت نشد" };
            }

            // The repository removes answers first because the FK is NoAction.
            await _unitOfWork.QuestionCourse.Delete(id, cancellationToken: cancellationToken);

            await _auditService.LogAsync(adminUserName, "Question-Delete", question.Title, cancellationToken: cancellationToken);
            return new Response { SuccessFul = true, Message = "پرسش و پاسخ‌های آن حذف شد" };
        }

        public async Task<Response> DeleteAnswer(int id, string adminUserName, CancellationToken cancellationToken = default)
        {
            var answer = await _unitOfWork.AnswerQuestion.GetById(id, cancellationToken: cancellationToken);

            if (answer == null)
            {
                return new Response { SuccessFul = false, ErrorType = ResponseErrorType.NotFound, Message = "پاسخی با این مشخصات یافت نشد" };
            }

            await _unitOfWork.AnswerQuestion.Delete(id, cancellationToken: cancellationToken);

            await _auditService.LogAsync(adminUserName, "Answer-Delete", answer.Description, cancellationToken: cancellationToken);
            return new Response { SuccessFul = true, Message = "پاسخ حذف شد" };
        }
    }
}
