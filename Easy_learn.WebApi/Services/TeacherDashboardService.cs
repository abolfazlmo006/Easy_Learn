using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Aggregated statistics for the teacher panel. The queries live in
    /// <see cref="ITeacherDashboardQuery"/> (persistence layer).
    /// </summary>
    public class TeacherDashboardService : ITeacherDashboardService
    {
        private readonly ITeacherDashboardQuery _query;

        public TeacherDashboardService(ITeacherDashboardQuery query)
        {
            _query = query;
        }

        public Task<TeacherDashboardDto> GetDashboardAsync(string userName)
            => _query.GetDashboardAsync(userName);

        public Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName)
            => _query.GetCourseDetailAsync(courseId, userName);

        public Task<PagedDto<TeacherQuestionDto>> GetQuestionsAsync(string userName, int page, int pageSize)
            => _query.GetQuestionsAsync(userName, page, pageSize);

        public Task<PagedDto<TeacherCommentDto>> GetCommentsAsync(string userName, int page, int pageSize)
            => _query.GetCommentsAsync(userName, page, pageSize);

        public Task<TeacherSalesDto> GetSalesAsync(string userName, int page, int pageSize)
            => _query.GetSalesAsync(userName, page, pageSize);
    }
}
