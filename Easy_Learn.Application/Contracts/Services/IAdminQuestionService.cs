using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IAdminQuestionService
    {
        Task<PagedDto<AdminQuestionListDto>> GetPaged(int page, int pageSize, string search);
        Task<Response> DeleteQuestion(int id, string adminUserName);
        Task<Response> DeleteAnswer(int id, string adminUserName);
    }
}
