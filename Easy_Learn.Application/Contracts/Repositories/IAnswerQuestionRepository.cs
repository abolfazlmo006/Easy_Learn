using Easy_Learn.Application.DTOs.AnswerQuestionDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IAnswerQuestionRepository : IGenericRepository<AnswerQuestionEntity>
    {
        new Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<GetAnswerQuestionListDto>> GetForQuestion(int QuestionCourseId, CancellationToken cancellationToken = default);
        Task<List<GetAnswerQuestionListDto>> GetForUser(string userId, CancellationToken cancellationToken = default);
        /// <summary>Newest <paramref name="take"/> answers of a user plus the total, paged in SQL.</summary>
        Task<(List<GetAnswerQuestionListDto> Items, int Total)> GetRecentForUser(string userId, int take, CancellationToken cancellationToken = default);
    }
}
