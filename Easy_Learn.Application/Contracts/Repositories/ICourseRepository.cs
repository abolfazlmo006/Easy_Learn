global using Easy_Learn.Application.DTOs.CourseDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ICourseRepository : IGenericRepository<CourseEntity>
    {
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
