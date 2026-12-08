using Easy_learn.WebApi.DTOs.TeacherDto;

namespace Easy_learn.WebApi.Contracts.Services
{
    public interface ITeacherDashboardService
    {
        Task<TeacherDashboardDto> GetDashboardAsync(string userName);
        Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName);
        Task<PagedDto<TeacherQuestionDto>> GetQuestionsAsync(string userName, int page, int pageSize);
        Task<PagedDto<TeacherCommentDto>> GetCommentsAsync(string userName, int page, int pageSize);
        Task<TeacherSalesDto> GetSalesAsync(string userName, int page, int pageSize);
    }
}
