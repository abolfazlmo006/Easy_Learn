using Easy_Learn.Application.DTOs.QuestionCourseDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IQuestionCourseService
    {
        Task Delete(int Id,string userName);
        Task<Response> Add(CreateQuestionCourseDto dto , string userName);
        Task<Response> Update(UpdateQuestionCourseDto dto);
        Task<List<GetQuestionCourseListDto>> GetQuestionsForCourse(int CourseId);
        Task<GetQuestionCourseDetailDto> GetQuestionDetail(int QuestionId);
        Task<List<GetQuestionCourseListDto>> GetQuestionsForUser(string userName);
    }
}
