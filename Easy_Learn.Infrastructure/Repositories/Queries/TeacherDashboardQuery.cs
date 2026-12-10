using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.DTOs.TeacherDto;
using Easy_Learn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Easy_Learn.Infrastructure.Repositories.Queries
{
    /// <summary>
    /// Aggregate reads for the teacher panel. Lives in the persistence layer
    /// so the dashboard service stays free of DbContext.
    /// </summary>
    public class TeacherDashboardQuery : ITeacherDashboardQuery
    {
        private readonly Easy_LearnDbContext _context;

        public TeacherDashboardQuery(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<TeacherDashboardDto> GetDashboardAsync(string userName, CancellationToken cancellationToken = default)
        {
            // One projection computes every counter as a correlated aggregate, so the
            // dashboard costs a single round trip instead of one per counter. The
            // recent-course list is a second (bounded) query.
            var dto = await _context.Teachers
                .AsNoTracking()
                .Where(t => t.User.UserName == userName)
                .Select(t => new TeacherDashboardDto
                {
                    CourseCount = t.Courses.Count(),
                    ApprovedCourseCount = t.Courses.Count(c => c.Status == CourseStatus.Approved),
                    PendingCourseCount = t.Courses.Count(c => c.Status != CourseStatus.Approved),
                    VideoCount = t.Courses.SelectMany(c => c.Videos).Count(),
                    StudentCount = t.Courses.SelectMany(c => c.Students).Select(s => s.UserId).Distinct().Count(),
                    QuestionCount = t.Courses.SelectMany(c => c.QuestionsCourse).Count(),
                    UnansweredQuestionCount = t.Courses.SelectMany(c => c.QuestionsCourse).Count(q => !q.AnswersQuestion.Any()),
                    CommentCount = t.Courses.SelectMany(c => c.Comments).Count(),
                    TotalRevenue = t.Courses.SelectMany(c => c.OrderDetails)
                        .Where(d => d.Order.IsPaid)
                        .Select(d => (decimal?)d.Course.Price)
                        .Sum() ?? 0m
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (dto == null)
            {
                return new TeacherDashboardDto();
            }

            dto.RecentCourses = await _context.Courses
                .AsNoTracking()
                .Where(c => c.Teacher.User.UserName == userName)
                .OrderByDescending(c => c.UpdateTime)
                .Take(6)
                .Select(c => new TeacherCourseCardDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Image = c.Image,
                    IsSuccess = c.Status == CourseStatus.Approved,
                    IsFree = c.IsFree,
                    Price = c.Price,
                    StudentCount = c.Students.Count,
                    VideoCount = c.Videos.Count
                })
                .ToListAsync(cancellationToken);

            return dto;
        }

        public async Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName, CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses
                .AsNoTracking()
                .Where(c => c.Id == courseId && c.Teacher.User.UserName == userName)
                .Select(c => new TeacherCourseDetailDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    ShortDescription = c.ShortDescription,
                    Image = c.Image,
                    IsSuccess = c.Status == CourseStatus.Approved,
                    IsFree = c.IsFree,
                    Price = c.Price,
                    Status = c.Status.ToString(),
                    CourseLevel = c.CourseLevel,
                    CreateTime = c.CreateTime,
                    StudentCount = c.Students.Count,
                    Students = c.Students.Select(s => new TeacherStudentDto
                    {
                        FullName = s.User.Full_Name,
                        UserName = s.User.UserName,
                        Email = s.User.Email
                    }).ToList(),
                    Videos = c.Videos.Select(v => new TeacherVideoDto
                    {
                        Id = v.Id,
                        VideoTitle = v.VideoTitle,
                        VideoAddress = v.VideoAddress,
                        IsSuccess = v.IsSuccess
                    }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (course != null)
            {
                course.Revenue = await _context.OrderDetails
                    .Where(d => d.CourseId == courseId && d.Order.IsPaid)
                    .Select(d => (decimal?)d.Course.Price)
                    .SumAsync(cancellationToken) ?? 0m;
            }

            return course;
        }

        public async Task<PagedDto<TeacherQuestionDto>> GetQuestionsAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var courseIds = await GetCourseIdsAsync(userName, cancellationToken: cancellationToken);
            if (!courseIds.Any())
            {
                return new PagedDto<TeacherQuestionDto>();
            }

            var query = _context.QuestionsCourse
                .AsNoTracking()
                .Where(q => courseIds.Contains(q.CourseId));

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(q => q.CreatedTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(q => new TeacherQuestionDto
                {
                    Id = q.Id,
                    Title = q.Title,
                    CourseId = q.CourseId,
                    CourseName = q.Course.Name,
                    StudentName = q.User.Full_Name,
                    CreatedTime = q.CreatedTime,
                    AnswerCount = q.AnswersQuestion.Count
                })
                .ToListAsync(cancellationToken);

            return new PagedDto<TeacherQuestionDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<PagedDto<TeacherCommentDto>> GetCommentsAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var courseIds = await GetCourseIdsAsync(userName, cancellationToken: cancellationToken);
            if (!courseIds.Any())
            {
                return new PagedDto<TeacherCommentDto>();
            }

            var query = _context.Comments
                .AsNoTracking()
                .Where(c => courseIds.Contains(c.CourseId));

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(c => c.CreateTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new TeacherCommentDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    CourseId = c.CourseId,
                    CourseName = c.Course.Name,
                    StudentName = c.User.Full_Name,
                    CreateTime = c.CreateTime,
                    IsSuccess = c.IsSuccess,
                    LikeCount = _context.CommentReactions.Count(r => r.CommentId == c.Id && r.IsLike)
                })
                .ToListAsync(cancellationToken);

            return new PagedDto<TeacherCommentDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<TeacherSalesDto> GetSalesAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var dto = new TeacherSalesDto { Page = page, PageSize = pageSize };
            var courseIds = await GetCourseIdsAsync(userName, cancellationToken: cancellationToken);
            if (!courseIds.Any())
            {
                return dto;
            }

            dto.TotalRevenue = await _context.OrderDetails
                .Where(d => courseIds.Contains(d.CourseId) && d.Order.IsPaid)
                .Select(d => (decimal?)d.Course.Price)
                .SumAsync(cancellationToken) ?? 0m;

            dto.SaleCount = await _context.OrderDetails
                .CountAsync(d => courseIds.Contains(d.CourseId) && d.Order.IsPaid, cancellationToken);

            dto.TotalItems = dto.SaleCount;

            dto.Items = await _context.OrderDetails
                .AsNoTracking()
                .Where(d => courseIds.Contains(d.CourseId) && d.Order.IsPaid)
                .OrderByDescending(d => d.Order.BuyTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(d => new TeacherSaleDto
                {
                    OrderId = d.OrderId,
                    CourseId = d.CourseId,
                    CourseName = d.Course.Name,
                    StudentName = d.Order.User.Full_Name,
                    Price = d.Course.Price,
                    BuyTime = d.Order.BuyTime
                })
                .ToListAsync(cancellationToken);

            return dto;
        }

        private async Task<List<int>> GetCourseIdsAsync(string userName, CancellationToken cancellationToken = default)
        {
            var teacherId = await _context.Teachers
                .AsNoTracking()
                .Where(t => t.User.UserName == userName)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (teacherId == null)
            {
                return new List<int>();
            }

            return await _context.Courses
                .AsNoTracking()
                .Where(c => c.TeacherId == teacherId)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
