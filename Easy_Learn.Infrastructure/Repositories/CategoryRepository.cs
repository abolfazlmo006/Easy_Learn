namespace Easy_Learn.Infrastructure.Repositories
{
    public class CategoryRepository : GenericRepository<CategoryEntity>, ICategoryRepository
    {
        private readonly Easy_LearnDbContext _context;
        public CategoryRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public new async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _context.Categories.Where(c => c.Id == Id).ExecuteDeleteAsync(cancellationToken);
        }
    }
}
