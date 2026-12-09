using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.DTOs.QuestionCourseDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IQuestionCourseRepository : IGenericRepository<QuestionCourseEntity>
    {
        /// <summary>Admin moderation list of all course questions with search and paging.</summary>
        Task<PagedDto<AdminQuestionListDto>> GetPagedForAdmin(int page, int pageSize, string search);
        Task Delete(int Id);
        Task<List<GetQuestionCourseListDto>> GetQuestionCourseList(int CourseId);
        Task<GetQuestionCourseDetailDto> GetQuestionCourseDetail(int Id);
        Task<List<GetQuestionCourseListDto>> GetQuestionCourseListForUser(string UserId);
    }
}
