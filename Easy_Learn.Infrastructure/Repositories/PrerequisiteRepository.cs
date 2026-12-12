namespace Easy_Learn.Infrastructure.Repositories
{
    public class PrerequisiteRepository : GenericRepository<PrerequisiteEntity>, IPrerequisiteRepository
    {
        private readonly Easy_LearnDbContext _context;
        public PrerequisiteRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<string>> GetPrerequisiteForCourse(int courseId, CancellationToken cancellationToken = default)
        {
            var prerequisites = await _context.Prerequisites.AsNoTracking().Where(p => p.CourseId == courseId).Select(p => p.Name).ToListAsync(cancellationToken);
            return prerequisites;
        }
        public async Task DeleteByCourse(int courseId, CancellationToken cancellationToken = default)
        {
            await _context.Prerequisites.Where(p => p.CourseId == courseId).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
