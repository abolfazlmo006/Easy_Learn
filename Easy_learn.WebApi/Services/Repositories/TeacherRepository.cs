using Easy_Learn.Application.DTOs.TeacherDto;
using Easy_Learn.Application.DTOs.TeacherDto.Validators;

namespace Easy_learn.WebApi.Services.Repositories
{
    public class TeacherRepository : GenericRepository<TeacherEntity>, ITeacherRepository
    {
        private readonly Easy_LearnDbContext _context;
        public TeacherRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task Delete(int Id)
        {
            await _context.Teachers.Where(t=> t.Id == Id).ExecuteDeleteAsync();
        }

        public async Task<List<GetRequestForTeacherDto>> GetRequestForTeacher()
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
                }).ToListAsync();

            return entity;
        }

        public async Task RequestForTeacher(RequestForTeacherEntity entity)
        {
            await _context.RequestForTeachers.AddAsync(entity);
        }

        public async Task<string> VerifyRequestForTeacher(int RequestForTeacher_Id)
        {
            var re = await _context.RequestForTeachers.FindAsync(RequestForTeacher_Id);
            if (re == null)
            {
                return null;
            }

            var UserId = re.UserId;

            // Approving twice must not create a duplicate teacher profile
            var hasTeacherProfile = await _context.Teachers.AnyAsync(t => t.UserId == UserId);
            if (!hasTeacherProfile)
            {
                _context.Teachers.Add(new TeacherEntity { UserId = UserId });
            }

            re.Status = RequestStatus.Approved;
            re.RejectReason = null;
            re.VerifiedTime = DateTime.UtcNow;

            return UserId;
        }

        public async Task<bool> RejectRequestForTeacher(int RequestForTeacher_Id, string reason)
        {
            var re = await _context.RequestForTeachers.FindAsync(RequestForTeacher_Id);
            if (re == null || re.Status == RequestStatus.Approved)
            {
                return false;
            }

            re.Status = RequestStatus.Rejected;
            re.RejectReason = reason;
            re.VerifiedTime = DateTime.UtcNow;
            return true;
        }

        public async Task<TeacherEntity> GetByUserIdWithCourses(string userId)
        {
            return await _context.Teachers
                .AsNoTracking()
                .Include(t => t.Courses)
                .FirstOrDefaultAsync(t => t.UserId == userId);
        }

        public async Task<bool> AnyByUserId(string userId)
        {
            return await _context.Teachers.AnyAsync(t => t.UserId == userId);
        }
    }
}
