global using Easy_Learn.Application.Contracts.Repositories;

namespace Easy_learn.WebApi.Services.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly Easy_LearnDbContext _context;

        public UserRepository(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<int?> GetWithIncludeId(string username, string include, CancellationToken cancellationToken = default)
        {
            switch (include)
            {
                case "Teacher":
                    var u = await _context.Users.AsNoTracking().Where(u=> u.UserName == username).Select(u=> u.Teacher.Id)
                      .FirstOrDefaultAsync(cancellationToken);
                    return u;
                case "RequestForTeacher":
                    var u3 = await _context.Users.AsNoTracking().Select(u => new
                    {
                        u.RequestForTeacher.Id,
                        u.UserName
                    }).FirstOrDefaultAsync(u => u.UserName == username, cancellationToken);
                    return u3.Id;
                default:
                    return null;
            }
        }

        public async Task<bool> IsStudent(string userId, int courseId, CancellationToken cancellationToken = default)
        {

            var result = await _context.CourseEntityUserEntities.AsNoTracking().FirstOrDefaultAsync(o=> o.CourseId == courseId && o.UserId == userId, cancellationToken);

            return result == null ? false : true;
        }
    }
}
