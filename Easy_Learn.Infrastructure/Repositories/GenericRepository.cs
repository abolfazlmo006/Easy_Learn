namespace Easy_Learn.Infrastructure.Repositories
{
    public class GenericRepository<TEntity> : IGenericRepository<TEntity> where TEntity : class
    {
        private readonly Easy_LearnDbContext _context;

        public GenericRepository(Easy_LearnDbContext context)
        {
            _context = context;
        }

        public async Task<TEntity> Add(TEntity entity, CancellationToken cancellationToken = default)
        {
            var user = await _context.Set<TEntity>().AddAsync(entity, cancellationToken);
            return user.Entity;
        }

        public Task AddRange(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            // Stage only: the UnitOfWork owns the single commit point.
            _context.Set<TEntity>().AddRange(entities);
            return Task.CompletedTask;
        }

        public async Task<List<TEntity>> GetAll(CancellationToken cancellationToken = default)
        {
            // Read-only listing: no caller mutates the returned entities.
            var Entities = await _context.Set<TEntity>().AsNoTracking().ToListAsync(cancellationToken);
            return Entities;
        }

        public async Task<TEntity> GetById(int id, CancellationToken cancellationToken = default)
        {
            var Entity = await _context.Set<TEntity>().FindAsync(new object[] { id }, cancellationToken);
            return Entity;
        }

        public Task Update(TEntity entity, CancellationToken cancellationToken = default)
        {
            _context.Entry(entity).State = EntityState.Modified;
            return Task.CompletedTask;
        }

        public async Task Delete(int id, CancellationToken cancellationToken = default)
        {
            var entity = await GetById(id, cancellationToken: cancellationToken);
            if (entity != null)
            {
                _context.Set<TEntity>().Remove(entity);
            }
        }
    }
}
