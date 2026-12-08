using Easy_Learn.Data;
using Easy_learn.WebApi.Contracts.Services;
using Easy_learn.WebApi.DTOs.TeacherDto;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Aggregated statistics for the teacher panel.
    /// Revenue is computed from the current course price because order items do not store a price snapshot.
    /// </summary>
    public class TeacherDashboardService : ITeacherDashboardService
    {
        private readonly Easy_LearnDbContext _context;

        public TeacherDashboardService(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<TeacherDashboardDto> GetDashboardAsync(string userName)
        {
            var dto = new TeacherDashboardDto();

            var teacherId = await _context.Teachers
                .AsNoTracking()
                .Where(t => t.User.UserName == userName)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();

            if (teacherId == null)
            {
                return dto;
            }

            var courseIds = await _context.Courses
                .AsNoTracking()
                .Where(c => c.TeacherId == teacherId)
                .Select(c => c.Id)
                .ToListAsync();

            dto.CourseCount = courseIds.Count;
            dto.ApprovedCourseCount = await _context.Courses.CountAsync(c => c.TeacherId == teacherId && c.IsSuccess);
            dto.PendingCourseCount = await _context.Courses.CountAsync(c => c.TeacherId == teacherId && !c.IsSuccess);
            dto.VideoCount = await _context.Videos.CountAsync(v => courseIds.Contains(v.CourseId));
            dto.StudentCount = await _context.CourseEntityUserEntities
                .Where(e => courseIds.Contains(e.CourseId))
                .Select(e => e.UserId)
                .Distinct()
                .CountAsync();
            dto.QuestionCount = await _context.QuestionsCourse.CountAsync(q => courseIds.Contains(q.CourseId));
            dto.UnansweredQuestionCount = await _context.QuestionsCourse
                .CountAsync(q => courseIds.Contains(q.CourseId) && !q.AnswersQuestion.Any());
            dto.CommentCount = await _context.Comments.CountAsync(c => courseIds.Contains(c.CourseId));
            dto.TotalRevenue = await _context.OrderDetails
                .Where(d => courseIds.Contains(d.CourseId) && d.Order.Finaly)
                .Select(d => (long?)d.Course.Price)
                .SumAsync() ?? 0;

            dto.RecentCourses = await _context.Courses
                .AsNoTracking()
                .Where(c => c.TeacherId == teacherId)
                .OrderByDescending(c => c.UpdateTime)
                .Take(6)
                .Select(c => new TeacherCourseCardDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Image = c.Image,
                    IsSuccess = c.IsSuccess,
                    IsFree = c.IsFree,
                    Price = c.Price,
                    StudentCount = c.Students.Count,
                    VideoCount = c.Videos.Count
                })
                .ToListAsync();

            return dto;
        }

        public async Task<TeacherCourseDetailDto> GetCourseDetailAsync(int courseId, string userName)
        {
            var course = await _context.Courses
                .AsNoTracking()
                .Where(c => c.Id == courseId && c.Teacher.User.UserName == userName)
                .Select(c => new TeacherCourseDetailDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Short_Description = c.Short_Description,
                    Image = c.Image,
                    IsSuccess = c.IsSuccess,
                    IsFree = c.IsFree,
                    Price = c.Price,
                    Status = c.Status,
                    Level_Course = c.Level_Course,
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
                        Title_Video = v.Title_Video,
                        Address_Video = v.Address_Video,
                        IsSuccess = v.IsSuccess
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (course != null)
            {
                course.Revenue = await _context.OrderDetails
                    .Where(d => d.CourseId == courseId && d.Order.Finaly)
                    .Select(d => (long?)d.Course.Price)
                    .SumAsync() ?? 0;
            }

            return course;
        }
    }
}
