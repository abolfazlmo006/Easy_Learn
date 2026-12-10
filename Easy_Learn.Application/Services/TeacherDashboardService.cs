using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Services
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

        public Task<TeacherDashboardDto> GetDashboardAsync(string userName, CancellationToken cancellationToken = default)
            => _query.GetDashboardAsync(userName, cancellationToken: cancellationToken);

        public Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName, CancellationToken cancellationToken = default)
            => _query.GetCourseDetailAsync(courseId, userName, cancellationToken: cancellationToken);

        public Task<PagedDto<TeacherQuestionDto>> GetQuestionsAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
            => _query.GetQuestionsAsync(userName, page, pageSize, cancellationToken: cancellationToken);

        public Task<PagedDto<TeacherCommentDto>> GetCommentsAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
            => _query.GetCommentsAsync(userName, page, pageSize, cancellationToken: cancellationToken);

        public Task<TeacherSalesDto> GetSalesAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
            => _query.GetSalesAsync(userName, page, pageSize, cancellationToken: cancellationToken);
    }
}
