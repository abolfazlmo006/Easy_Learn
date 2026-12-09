using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Contracts.Queries
{
    /// <summary>
    /// Read model behind the teacher panel. Implemented in the persistence
    /// layer so the dashboard service never touches the DbContext.
    /// </summary>
    public interface ITeacherDashboardQuery
    {
        Task<TeacherDashboardDto> GetDashboardAsync(string userName);
        Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName);
        Task<PagedDto<TeacherQuestionDto>> GetQuestionsAsync(string userName, int page, int pageSize);
        Task<PagedDto<TeacherCommentDto>> GetCommentsAsync(string userName, int page, int pageSize);
        Task<TeacherSalesDto> GetSalesAsync(string userName, int page, int pageSize);
    }
}
