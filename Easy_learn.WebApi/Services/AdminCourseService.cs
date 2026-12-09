using Easy_Learn.Data;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Course moderation for the admin panel.
    /// </summary>
    public class AdminCourseService : IAdminCourseService
    {
        private readonly Easy_LearnDbContext _context;
        private readonly IAuditService _auditService;

        public AdminCourseService(Easy_LearnDbContext context, IAuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        public async Task<PagedDto<AdminCourseListDto>> GetPaged(int page, int pageSize, string search, string status)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Courses
                .IgnoreQueryFilters()
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(c =>
                    c.Name.Contains(search) ||
                    c.Teacher.User.Full_Name.Contains(search));
            }

            query = status switch
            {
                "approved" => query.Where(c => c.Status == CourseStatus.Approved),
                "pending" => query.Where(c => c.Status != CourseStatus.Approved),
                "rejected" => query.Where(c => c.Status == CourseStatus.Rejected),
                _ => query
            };

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new AdminCourseListDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Image = c.Image,
                    Price = c.Price,
                    IsFree = c.IsFree,
                    IsSuccess = c.Status == CourseStatus.Approved,
                    RejectReason = c.RejectReason,
                    CreateTime = c.CreateTime,
                    TeacherName = c.Teacher.User.Full_Name,
                    CategoryName = c.Category.Title,
                    StudentCount = c.Students.Count,
                    VideoCount = c.Videos.Count,
                    IsDeleted = c.IsDeleted
                })
                .ToListAsync();

            return new PagedDto<AdminCourseListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<Response> Reject(int id, string reason, string adminUserName)
        {
            var response = new Response();
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == id);
            if (course == null)
            {
                response.Message = "دوره‌ای با این مشخصات یافت نشد";
                response.SuccessFul = false;
                return response;
            }

            course.Status = CourseStatus.Rejected;
            course.RejectReason = reason;
            course.UpdateTime = DateTime.Now;
            await _context.SaveChangesAsync();

            await _auditService.LogAsync(adminUserName, "Course-Reject", $"{course.Name}: {reason}");

            response.Message = $"دوره {course.Name} رد شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
