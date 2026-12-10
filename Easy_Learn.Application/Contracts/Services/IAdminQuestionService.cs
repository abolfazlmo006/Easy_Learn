using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IAdminQuestionService
    {
        Task<PagedDto<AdminQuestionListDto>> GetPaged(int page, int pageSize, string search, CancellationToken cancellationToken = default);
        Task<Response> DeleteQuestion(int id, string adminUserName, CancellationToken cancellationToken = default);
        Task<Response> DeleteAnswer(int id, string adminUserName, CancellationToken cancellationToken = default);
    }
}
