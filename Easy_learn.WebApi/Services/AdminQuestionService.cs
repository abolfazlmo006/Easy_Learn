using Easy_Learn.Data;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Moderation of course questions and answers for the admin panel.
    /// </summary>
    public class AdminQuestionService : IAdminQuestionService
    {
        private readonly Easy_LearnDbContext _context;
        private readonly IAuditService _auditService;

        public AdminQuestionService(Easy_LearnDbContext context, IAuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        public async Task<PagedDto<AdminQuestionListDto>> GetPaged(int page, int pageSize, string search)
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

            var total = await query.CountAsync();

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
                .ToListAsync();

            return new PagedDto<AdminQuestionListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<Response> DeleteQuestion(int id, string adminUserName)
        {
            var question = await _context.QuestionsCourse
                .AsNoTracking()
                .FirstOrDefaultAsync(q => q.Id == id);

            if (question == null)
            {
                return new Response { SuccessFul = false, Message = "پرسشی با این مشخصات یافت نشد" };
            }

            // FK is NoAction, so answers must go first
            await _context.AnswerQuestions
                .Where(a => a.QuestionCourseId == id)
                .ExecuteDeleteAsync();
            await _context.QuestionsCourse
                .Where(q => q.Id == id)
                .ExecuteDeleteAsync();

            await _auditService.LogAsync(adminUserName, "Question-Delete", question.Title);
            return new Response { SuccessFul = true, Message = "پرسش و پاسخ‌های آن حذف شد" };
        }

        public async Task<Response> DeleteAnswer(int id, string adminUserName)
        {
            var answer = await _context.AnswerQuestions
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (answer == null)
            {
                return new Response { SuccessFul = false, Message = "پاسخی با این مشخصات یافت نشد" };
            }

            await _context.AnswerQuestions
                .Where(a => a.Id == id)
                .ExecuteDeleteAsync();

            await _auditService.LogAsync(adminUserName, "Answer-Delete", answer.Description);
            return new Response { SuccessFul = true, Message = "پاسخ حذف شد" };
        }
    }
}
