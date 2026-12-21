using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Domain.Enums;
using Microsoft.Identity.Client;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class FavoriteRepository : GenericRepository<FavoriteEntity>, IFavoriteRepository
    {
        private readonly Easy_LearnDbContext _context;
        public FavoriteRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task Delete(string userId, int courseId, CancellationToken cancellationToken = default)
        {
            await _context.Favorites.Where(f => f.UserId == userId && f.CourseId == courseId).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<List<string>> GetByUser(string userId, CancellationToken cancellationToken = default)
        {
            var names = await _context.Favorites.AsNoTracking().Where(f => f.UserId == userId).Select(f => f.Course.Name).ToListAsync(cancellationToken);
            return names;
        }

        public async Task<List<CourseListDto>> GetCoursesByUser(string userId, CancellationToken cancellationToken = default)
        {
            return await _context.Favorites
                .AsNoTracking()
                .Where(f => f.UserId == userId && !f.Course.IsDeleted)
                .OrderByDescending(f => f.CourseId)
                .Select(f => new CourseListDto
                {
                    Id = f.Course.Id,
                    Name = f.Course.Name,
                    ShortDescription = f.Course.ShortDescription,
                    Teacher_Name = f.Course.Teacher.User.Full_Name,
                    Price = f.Course.Price,
                    Length_Course = f.Course.Length,
                    Status = f.Course.Status.ToString(),
                    IsFree = f.Course.IsFree,
                    IsSuccess = f.Course.Status == CourseStatus.Approved,
                    Image = f.Course.Image
                })
                .ToListAsync(cancellationToken);
        }
    }
}
