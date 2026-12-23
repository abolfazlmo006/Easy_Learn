namespace Easy_Learn.Application.Contracts.Services
{
    public interface ICourseService
    {
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<PagedDto<CourseListDto>> GetAll(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<CourseDetailDto?> Get(int Id, string? UserName, CancellationToken cancellationToken = default);
        Task<Response> Add(CreateCourseDto dto, string UserName, bool canChangeStatus = false, CancellationToken cancellationToken = default);
        Task<Response> Update(UpdateCourseDto dto, int Id, bool canChangeStatus, CancellationToken cancellationToken = default);
        Task<List<CourseDetailDto>> GetByAdmin(CancellationToken cancellationToken = default);
        Task Verify(int CourseId, CancellationToken cancellationToken = default);
        Task Buy(int CourseId, string UserName, CancellationToken cancellationToken = default);
        Task<PagedDto<CourseListDto>> GetByUser(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<TeacherCoursePageDto> GetByTeacher(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<PagedDto<CourseListDto>> GetByCategory(int CategoryId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        /// <summary>Courses with advanced filters + paging</summary>
        Task<(List<CourseListDto> Items, int Total)> GetFiltered(
            int page, int pageSize, string search, int? categoryId,
            string level, string priceType, string sort, CancellationToken cancellationToken = default);

    }
}
