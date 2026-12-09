using Easy_Learn.Application.DTOs.AnswerQuestionDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IAnswerQuestionRepository : IGenericRepository<AnswerQuestionEntity>
    {
        Task Delete(int Id);
        Task<List<GetAnswerQuestionListDto>> GetForQuestion(int QuestionCourseId);
        Task<List<GetAnswerQuestionListDto>> GetForUser(string userId);
    }
}
