using Easy_learn.WebApi.DTOs.AdminDto;
using Easy_learn.WebApi.Services.Base;

namespace Easy_learn.WebApi.Contracts.Services
{
    public interface IAdminQuestionService
    {
        Task<PagedDto<AdminQuestionListDto>> GetPaged(int page, int pageSize, string search);
        Task<Response> DeleteQuestion(int id, string adminUserName);
        Task<Response> DeleteAnswer(int id, string adminUserName);
    }
}
