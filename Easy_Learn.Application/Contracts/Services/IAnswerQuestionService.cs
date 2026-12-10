using Easy_Learn.Application.DTOs.AnswerQuestionDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IAnswerQuestionService
    {
        Task<Response> Delete(int Id, CancellationToken cancellationToken = default);
        Task<Response> Add(CreateAnswerQuestionDto dto, string userName, CancellationToken cancellationToken = default);
        Task<Response> Update(UpdateAnswerQuestionDto dto, CancellationToken cancellationToken = default);
        Task<List<GetAnswerQuestionListDto>> GetAnswersForUser(string userName, CancellationToken cancellationToken = default);
    }
}
