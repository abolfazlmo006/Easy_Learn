using Easy_Learn.Application.DTOs.AnswerQuestionDto;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class AnswerQuestionRepository : GenericRepository<AnswerQuestionEntity>, IAnswerQuestionRepository
    {
        private readonly Easy_LearnDbContext _context;
        public AnswerQuestionRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public new async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _context.AnswerQuestions.Where(a => a.Id == Id).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<List<GetAnswerQuestionListDto>> GetForQuestion(int QuestionCourseId, CancellationToken cancellationToken = default)
        {
            var answers = await _context.AnswerQuestions.AsNoTracking().Where(a => a.QuestionCourseId == QuestionCourseId).Select(a => new GetAnswerQuestionListDto()
            {
                CreatedTime = a.CreatedTime,
                Id = a.Id,
                Description = a.Description,
                Full_Name = a.User.Full_Name,
                UserName = a.User.UserName,
                QuestionCourseId = a.QuestionCourseId
            }).ToListAsync(cancellationToken);

            return answers;
        }

        public async Task<List<GetAnswerQuestionListDto>> GetForUser(string userId, CancellationToken cancellationToken = default)
        {
            var answers = await _context.AnswerQuestions.AsNoTracking().Where(a => a.UserId == userId).Select(a => new GetAnswerQuestionListDto()
            {
                CreatedTime = a.CreatedTime,
                Id = a.Id,
                Description = a.Description,
                Full_Name = a.User.Full_Name,
                QuestionCourseId = a.QuestionCourseId
            }).ToListAsync(cancellationToken);

            return answers;
        }

        public async Task<(List<GetAnswerQuestionListDto> Items, int Total)> GetRecentForUser(string userId, int take, CancellationToken cancellationToken = default)
        {
            var query = _context.AnswerQuestions.AsNoTracking().Where(a => a.UserId == userId);

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(a => a.CreatedTime)
                .ThenByDescending(a => a.Id)
                .Take(take)
                .Select(a => new GetAnswerQuestionListDto()
                {
                    CreatedTime = a.CreatedTime,
                    Id = a.Id,
                    Description = a.Description,
                    Full_Name = a.User.Full_Name,
                    QuestionCourseId = a.QuestionCourseId
                })
                .ToListAsync(cancellationToken);

            return (items, total);
        }
    }
}
