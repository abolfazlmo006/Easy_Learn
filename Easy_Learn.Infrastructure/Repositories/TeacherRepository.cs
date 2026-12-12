using Easy_Learn.Application.DTOs.TeacherDto;
using Easy_Learn.Application.DTOs.TeacherDto.Validators;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class TeacherRepository : GenericRepository<TeacherEntity>, ITeacherRepository
    {
        private readonly Easy_LearnDbContext _context;
        public TeacherRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public new async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _context.Teachers.Where(t => t.Id == Id).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<List<GetRequestForTeacherDto>> GetRequestForTeacher(CancellationToken cancellationToken = default)
        {
            var entity = await _context.RequestForTeachers
                .AsNoTracking()
                .OrderByDescending(r => r.CreatedTime)
                .Select(r => new GetRequestForTeacherDto
                {
                    Id = r.Id,
                    Address_Resumes = r.Address_Resumes,
                    Description = r.Description,
                    Email = r.Email,
                    Mobile = r.Mobile,
                    Status = r.Status.ToString(),
                    RejectReason = r.RejectReason,
                    CreatedTime = r.CreatedTime,
                    FullName = r.User.Full_Name,
                    UserName = r.User.UserName
                }).ToListAsync(cancellationToken);

            return entity;
        }

        public async Task RequestForTeacher(RequestForTeacherEntity entity, CancellationToken cancellationToken = default)
        {
            await _context.RequestForTeachers.AddAsync(entity, cancellationToken);
        }

        public async Task<string> VerifyRequestForTeacher(int RequestForTeacher_Id, CancellationToken cancellationToken = default)
        {
            var re = await _context.RequestForTeachers.FindAsync(new object[] { RequestForTeacher_Id }, cancellationToken);
            if (re == null)
            {
                return null;
            }

            var UserId = re.UserId;

            // Approving twice must not create a duplicate teacher profile
            var hasTeacherProfile = await _context.Teachers.AnyAsync(t => t.UserId == UserId, cancellationToken);
            if (!hasTeacherProfile)
            {
                _context.Teachers.Add(new TeacherEntity { UserId = UserId });
            }

            re.Status = RequestStatus.Approved;
            re.RejectReason = null;
            re.VerifiedTime = DateTime.UtcNow;

            return UserId;
        }

        public async Task<bool> RejectRequestForTeacher(int RequestForTeacher_Id, string reason, CancellationToken cancellationToken = default)
        {
            var re = await _context.RequestForTeachers.FindAsync(new object[] { RequestForTeacher_Id }, cancellationToken);
            if (re == null || re.Status == RequestStatus.Approved)
            {
                return false;
            }

            re.Status = RequestStatus.Rejected;
            re.RejectReason = reason;
            re.VerifiedTime = DateTime.UtcNow;
            return true;
        }

        public async Task<TeacherEntity> GetByUserIdWithCourses(string userId, CancellationToken cancellationToken = default)
        {
            return await _context.Teachers
                .AsNoTracking()
                .Include(t => t.Courses)
                .FirstOrDefaultAsync(t => t.UserId == userId, cancellationToken);
        }

        public async Task<bool> AnyByUserId(string userId, CancellationToken cancellationToken = default)
        {
            return await _context.Teachers.AnyAsync(t => t.UserId == userId, cancellationToken);
        }
    }
}
