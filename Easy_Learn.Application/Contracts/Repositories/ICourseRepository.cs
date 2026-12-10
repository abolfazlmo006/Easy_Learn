using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICourseRepository : IGenericRepository<CourseEntity>
    {
        /// <summary>Admin moderation list: includes soft-deleted courses with filters and paging.</summary>
        Task<PagedDto<AdminCourseListDto>> GetPagedForAdmin(int page, int pageSize, string search, string status, CancellationToken cancellationToken = default);
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<CourseListDto>> GetList(CancellationToken cancellationToken = default);
        Task<CourseDetailDto> Get(int Id, CancellationToken cancellationToken = default);
        Task<List<CourseDetailDto>> GetByAdmin(CancellationToken cancellationToken = default);
        Task Verify(int CourseId, CancellationToken cancellationToken = default);
        Task<List<CourseListDto>> GetCourseByUser(string UserId, CancellationToken cancellationToken = default);
        /// <summary>Newest <paramref name="take"/> courses a user is enrolled in plus the total, paged in SQL.</summary>
        Task<(List<CourseListDto> Items, int Total)> GetRecentByUser(string UserId, int take, CancellationToken cancellationToken = default);
        Task<List<CourseListDto>> GetCourseByTeacher(int TeacherId, CancellationToken cancellationToken = default);
        Task<List<CourseListDto>> GetCourseByCategory(int CategoryId, CancellationToken cancellationToken = default);
        /// <summary>Courses with advanced filters + paging (approved courses only)</summary>
        Task<(List<CourseListDto> Items, int Total)> GetFiltered(
            int page, int pageSize, string search, int? categoryId,
            string level, string priceType, string sort, CancellationToken cancellationToken = default);

    }
}
