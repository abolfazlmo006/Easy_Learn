using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.DTOs.QuestionCourseDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IQuestionCourseRepository : IGenericRepository<QuestionCourseEntity>
    {
        /// <summary>Admin moderation list of all course questions with search and paging.</summary>
        Task<PagedDto<AdminQuestionListDto>> GetPagedForAdmin(int page, int pageSize, string search, CancellationToken cancellationToken = default);
        new Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<PagedDto<GetQuestionCourseListDto>> GetQuestionCourseList(int CourseId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<GetQuestionCourseDetailDto> GetQuestionCourseDetail(int Id, CancellationToken cancellationToken = default);
        Task<List<GetQuestionCourseListDto>> GetQuestionCourseListForUser(string UserId, CancellationToken cancellationToken = default);
        /// <summary>Newest <paramref name="take"/> questions of a user plus the total, paged in SQL.</summary>
        Task<(List<GetQuestionCourseListDto> Items, int Total)> GetRecentForUser(string UserId, int take, CancellationToken cancellationToken = default);
    }
}
