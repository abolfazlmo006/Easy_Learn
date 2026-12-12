using Easy_Learn.Application.DTOs.QuestionCourseDto;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class QuestionCourseRepository : GenericRepository<QuestionCourseEntity>, IQuestionCourseRepository
    {
        private readonly Easy_LearnDbContext _context;
        public QuestionCourseRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public new async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _context.AnswerQuestions.Where(a => a.QuestionCourseId == Id).ExecuteDeleteAsync(cancellationToken);
            await _context.QuestionsCourse.Where(q => q.Id == Id).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<GetQuestionCourseDetailDto> GetQuestionCourseDetail(int Id, CancellationToken cancellationToken = default)
        {
            var question = await _context.QuestionsCourse.AsNoTracking().Where(q => q.Id == Id).Select(q => new GetQuestionCourseDetailDto()
            {
                Id = q.Id,
                CreatedTime = q.CreatedTime,
                Full_Name = q.User.Full_Name,
                Title = q.Title,
                Description = q.Description,
                UserName = q.User.UserName
            }).FirstOrDefaultAsync(cancellationToken);

            return question;
        }

        public async Task<PagedDto<GetQuestionCourseListDto>> GetQuestionCourseList(int CourseId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);

            var query = _context.QuestionsCourse.AsNoTracking().Where(q => q.CourseId == CourseId);

            var total = await query.CountAsync(cancellationToken);

            var questions = await query.OrderBy(q => q.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(q => new GetQuestionCourseListDto()
            {
                Id = q.Id,
                CreatedTime = q.CreatedTime,
                Full_Name = q.User.Full_Name,
                Title = q.Title,
                UserName = q.User.UserName,
                AnswerCount = q.AnswersQuestion.Count
            }).ToListAsync(cancellationToken);

            return Paging.ToPage(questions, page, pageSize, total);
        }

        public async Task<List<GetQuestionCourseListDto>> GetQuestionCourseListForUser(string UserId, CancellationToken cancellationToken = default)
        {
            var questions = await _context.QuestionsCourse.AsNoTracking().Where(q => q.UserId == UserId).Select(q => new GetQuestionCourseListDto()
            {
                Id = q.Id,
                CreatedTime = q.CreatedTime,
                Full_Name = q.User.Full_Name,
                Title = q.Title,
                AnswerCount = q.AnswersQuestion.Count
            }).ToListAsync(cancellationToken);

            return questions;
        }

        public async Task<(List<GetQuestionCourseListDto> Items, int Total)> GetRecentForUser(string UserId, int take, CancellationToken cancellationToken = default)
        {
            var query = _context.QuestionsCourse.AsNoTracking().Where(q => q.UserId == UserId);

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(q => q.CreatedTime)
                .ThenByDescending(q => q.Id)
                .Take(take)
                .Select(q => new GetQuestionCourseListDto()
                {
                    Id = q.Id,
                    CreatedTime = q.CreatedTime,
                    Full_Name = q.User.Full_Name,
                    Title = q.Title,
                    AnswerCount = q.AnswersQuestion.Count
                })
                .ToListAsync(cancellationToken);

            return (items, total);
        }

        public async Task<PagedDto<AdminQuestionListDto>> GetPagedForAdmin(int page, int pageSize, string search, CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var query = _context.QuestionsCourse.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(q =>
                    q.Title.Contains(search) ||
                    q.User.Full_Name.Contains(search) ||
                    q.Course.Name.Contains(search));
            }

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(q => q.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(q => new AdminQuestionListDto
                {
                    Id = q.Id,
                    Title = q.Title,
                    CourseId = q.CourseId,
                    CourseName = q.Course.Name,
                    FullName = q.User.Full_Name,
                    UserName = q.User.UserName,
                    CreatedTime = q.CreatedTime,
                    AnswerCount = q.AnswersQuestion.Count
                })
                .ToListAsync(cancellationToken);

            return new PagedDto<AdminQuestionListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }
    }
}
