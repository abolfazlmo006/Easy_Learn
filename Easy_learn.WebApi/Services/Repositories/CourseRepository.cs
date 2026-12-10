global using Easy_Learn.Data;
global using Microsoft.EntityFrameworkCore;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.DTOs.Category;

namespace Easy_learn.WebApi.Services.Repositories
{
    public class CourseRepository : GenericRepository<CourseEntity>, ICourseRepository
    {
        private readonly Easy_LearnDbContext _context;
        public CourseRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            // Soft delete: the DbContext turns Remove into IsDeleted/DeletedAt. Children
            // (videos, prerequisites, comments, order lines) are kept for restore; a true
            // hard delete is what triggers the cascade/restrict rules configured per entity.
            var course = await _context.Courses.FindAsync(new object[] { Id }, cancellationToken);
            if (course == null)
            {
                return;
            }

            _context.Courses.Remove(course);
        }

        public async Task<CourseDetailDto> Get(int Id, CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses.AsNoTracking().Select(c=> new CourseDetailDto()
            {
                Id = c.Id,
                CreateTime = c.CreateTime,
                ShortDescription = c.ShortDescription,
                Description = c.Description,
                Price = c.Price,
                IsFree = c.IsFree,
                CourseLevel = c.CourseLevel,
                Name = c.Name,
                Number_Video = c.Videos.Count,
                Status = c.Status.ToString(),
                UpdateTime = c.UpdateTime,
                Teacher_Name = c.Teacher.User.Full_Name,
                IsSuccess = c.Status == CourseStatus.Approved,
                Image = c.Image,
                Category = new GetCategoryDto()
                {
                    Id = c.CategoryId,
                    Title = c.Category.Title
                }
            }).FirstOrDefaultAsync(c=> c.Id == Id, cancellationToken);
            return course;
        }

        public async Task<List<CourseDetailDto>> GetByAdmin(CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses.AsNoTracking().Select(c => new CourseDetailDto()
            {
                Id = c.Id,
                CreateTime = c.CreateTime,
                Description = c.Description,
                ShortDescription = c.ShortDescription,
                IsFree = c.IsFree,
                Price = c.Price,
                CourseLevel = c.CourseLevel,
                Name = c.Name,
                Number_Video = c.Videos.Count,
                Status = c.Status.ToString(),
                UpdateTime = c.UpdateTime,
                Teacher_Name = c.Teacher.User.Full_Name,
                IsSuccess = c.Status == CourseStatus.Approved,
                Image = c.Image,
                Category = new GetCategoryDto()
                {
                    Id = c.CategoryId,
                    Title = c.Category.Title
                }
            }).ToListAsync(cancellationToken);
            return course;
        }

        public async Task<List<CourseListDto>> GetCourseByCategory(int CategoryId, CancellationToken cancellationToken = default)
        {
            var courses = await _context.Courses.AsNoTracking().Where(c => c.CategoryId == CategoryId && c.Status == CourseStatus.Approved).Select(c => new CourseListDto()
            {
                Id = c.Id,
                IsSuccess = c.Status == CourseStatus.Approved,
                Image = c.Image,
                ShortDescription = c.ShortDescription,
                Status = c.Status.ToString(),
                Name = c.Name,
                IsFree = c.IsFree,
                Price = c.Price,
                Length_Course = c.Length,
                Teacher_Name = c.Teacher.User.Full_Name,
            }).ToListAsync(cancellationToken);

            
            return courses;
        }

        public async Task<List<CourseListDto>> GetCourseByTeacher(int TeacherId, CancellationToken cancellationToken = default)
        {
            var courses = await _context.Courses.AsNoTracking().Where(c => c.TeacherId == TeacherId).Select(c => new CourseListDto()
            {
                Id = c.Id,
                IsSuccess = c.Status == CourseStatus.Approved,
                Image = c.Image,
                ShortDescription = c.ShortDescription,
                Status = c.Status.ToString(),
                Name = c.Name,
                IsFree = c.IsFree,
                Price = c.Price,
                Length_Course = c.Length,
                Teacher_Name = c.Teacher.User.Full_Name,
            }).ToListAsync(cancellationToken);


            return courses;
        }

        public async Task<List<CourseListDto>> GetCourseByUser(string UserId, CancellationToken cancellationToken = default)
        {
            var courses = await _context.CourseEntityUserEntities.AsNoTracking().Where(c=> c.UserId == UserId).Select(c => new CourseListDto()
            {
                Id = c.CourseId,
                IsSuccess = c.Course.Status == CourseStatus.Approved,
                Image = c.Course.Image,
                Name = c.Course.Name,
                IsFree = c.Course.IsFree,
                Price = c.Course.Price,
                Length_Course = c.Course.Length,
                Teacher_Name = c.Course.Teacher.User.Full_Name,
            }).ToListAsync(cancellationToken);


            return courses;
        }

        public async Task<List<CourseListDto>> GetList(CancellationToken cancellationToken = default)
        {
            var list = await _context.Courses.Select(c => new CourseListDto
            {
                Id = c.Id,
                Name = c.Name,
                ShortDescription = c.ShortDescription,
                Status = c.Status.ToString(),
                IsFree = c.IsFree,
                Length_Course = c.Length,
                Price = c.Price,
                Teacher_Name = c.Teacher.User.Full_Name,
                IsSuccess = c.Status == CourseStatus.Approved,
                Image = c.Image
            }).AsNoTrackingWithIdentityResolution().Where(c=> c.IsSuccess).ToListAsync(cancellationToken);

            return list;
        }

        /// <summary>
        /// Approved courses with advanced filters and paging - all conditions run in SQL.
        /// </summary>
        public async Task<(List<CourseListDto> Items, int Total)> GetFiltered(
            int page, int pageSize, string search, int? categoryId,
            string level, string priceType, string sort, CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 8;
            if (pageSize > 24) pageSize = 24;

            var query = _context.Courses
                .AsNoTracking()
                .Where(c => c.Status == CourseStatus.Approved);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(c => c.Name.Contains(search) || c.ShortDescription.Contains(search));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
                query = query.Where(c => c.CategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(level))
                query = query.Where(c => c.CourseLevel == level);

            if (priceType == "free")
                query = query.Where(c => c.IsFree);
            else if (priceType == "paid")
                query = query.Where(c => !c.IsFree);

            var total = await query.CountAsync(cancellationToken);

            // Sorting
            query = sort switch
            {
                "cheap" => query.OrderBy(c => c.Price),
                "expensive" => query.OrderByDescending(c => c.Price),
                "newest" => query.OrderByDescending(c => c.CreateTime),
                "duration" => query.OrderByDescending(c => c.Length),
                _ => query.OrderBy(c => c.Id) // پیش‌فرض
            };

            var items = await query
                .Select(c => new CourseListDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    ShortDescription = c.ShortDescription,
                    Status = c.Status.ToString(),
                    IsFree = c.IsFree,
                    Length_Course = c.Length,
                    Price = c.Price,
                    Teacher_Name = c.Teacher.User.Full_Name,
                    IsSuccess = c.Status == CourseStatus.Approved,
                    Image = c.Image
                })
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, total);
        }

        public async Task Verify(int CourseId, CancellationToken cancellationToken = default)
        {
            var course = await GetById(CourseId, cancellationToken);

            course.Status = CourseStatus.Approved;
            course.RejectReason = null;
        }

        public async Task<PagedDto<AdminCourseListDto>> GetPagedForAdmin(int page, int pageSize, string search, string status, CancellationToken cancellationToken = default)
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

            var total = await query.CountAsync(cancellationToken);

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
                .ToListAsync(cancellationToken);

            return new PagedDto<AdminCourseListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }
    }
}
