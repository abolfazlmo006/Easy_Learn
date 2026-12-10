using Easy_Learn.Application.DTOs.AnswerQuestionDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IAnswerQuestionRepository : IGenericRepository<AnswerQuestionEntity>
    {
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<GetAnswerQuestionListDto>> GetForQuestion(int QuestionCourseId, CancellationToken cancellationToken = default);
        Task<List<GetAnswerQuestionListDto>> GetForUser(string userId, CancellationToken cancellationToken = default);
    }
}
