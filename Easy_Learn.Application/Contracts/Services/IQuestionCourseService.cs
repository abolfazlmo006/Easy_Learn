using Easy_Learn.Application.DTOs.QuestionCourseDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IQuestionCourseService
    {
        Task Delete(int Id,string userName, CancellationToken cancellationToken = default);
        Task<Response> Add(CreateQuestionCourseDto dto , string userName, CancellationToken cancellationToken = default);
        Task<Response> Update(UpdateQuestionCourseDto dto, CancellationToken cancellationToken = default);
        Task<List<GetQuestionCourseListDto>> GetQuestionsForCourse(int CourseId, CancellationToken cancellationToken = default);
        Task<GetQuestionCourseDetailDto> GetQuestionDetail(int QuestionId, CancellationToken cancellationToken = default);
        Task<List<GetQuestionCourseListDto>> GetQuestionsForUser(string userName, CancellationToken cancellationToken = default);
    }
}
