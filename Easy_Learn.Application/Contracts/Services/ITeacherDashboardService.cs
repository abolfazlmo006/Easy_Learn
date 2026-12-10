using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface ITeacherDashboardService
    {
        Task<TeacherDashboardDto> GetDashboardAsync(string userName, CancellationToken cancellationToken = default);
        Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName, CancellationToken cancellationToken = default);
        Task<PagedDto<TeacherQuestionDto>> GetQuestionsAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<PagedDto<TeacherCommentDto>> GetCommentsAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<TeacherSalesDto> GetSalesAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default);
    }
}
