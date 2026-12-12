namespace Easy_Learn.Infrastructure.Repositories
{
    public class RefreshTokenRepository : GenericRepository<RefreshTokenEntity>, IRefreshTokenRepository
    {
        private readonly Easy_LearnDbContext _context;

        public RefreshTokenRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public Task<RefreshTokenEntity?> GetByHash(string tokenHash, CancellationToken cancellationToken = default)
        {
            // Tracked: the rotation path revokes the row it loaded.
            return _context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
        }

        public Task RevokeFamily(string familyId, DateTime revokedAt, CancellationToken cancellationToken = default)
        {
            // Set-based and immediate: the whole family is dead even if the request later
            // fails, and it bypasses the tracked entities of the failed rotation attempt.
            // Version is bumped too: a rotation that already loaded a successor would
            // otherwise still match its `WHERE Version = <old>` and resurrect the family
            // with an unrevoked token.
            return _context.RefreshTokens
                .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(t => t.RevokedAt, revokedAt)
                        .SetProperty(t => t.Version, t => t.Version + 1),
                    cancellationToken);
        }
    }
}
