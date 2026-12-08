using Easy_learn.WebApi.DTOs.TeacherDto;

namespace Easy_learn.WebApi.Contracts.Services
{
    public interface ITeacherDashboardService
    {
        Task<TeacherDashboardDto> GetDashboardAsync(string userName);
        Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName);
        Task<List<TeacherQuestionDto>> GetQuestionsAsync(string userName);
        Task<List<TeacherCommentDto>> GetCommentsAsync(string userName);
        Task<TeacherSalesDto> GetSalesAsync(string userName);
    }
}
