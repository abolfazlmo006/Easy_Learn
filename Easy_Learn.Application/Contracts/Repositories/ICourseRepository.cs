global using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICourseRepository : IGenericRepository<CourseEntity>
    {
        /// <summary>Admin moderation list: includes soft-deleted courses with filters and paging.</summary>
        Task<PagedDto<AdminCourseListDto>> GetPagedForAdmin(int page, int pageSize, string search, string status);
        Task Delete(int Id);
        Task<List<CourseListDto>> GetList();
        Task<CourseDetailDto> Get(int Id);
        Task<List<CourseDetailDto>> GetByAdmin();
        Task Verify(int CourseId);
        Task<List<CourseListDto>> GetCourseByUser(string UserId);
        Task<List<CourseListDto>> GetCourseByTeacher(int TeacherId);
        Task<List<CourseListDto>> GetCourseByCategory(int CategoryId);
        /// <summary>Courses with advanced filters + paging (approved courses only)</summary>
        Task<(List<CourseListDto> Items, int Total)> GetFiltered(
            int page, int pageSize, string search, int? categoryId,
            string level, string priceType, string sort);

    }
}
