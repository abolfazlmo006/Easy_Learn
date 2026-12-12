namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IRefreshTokenRepository : IGenericRepository<RefreshTokenEntity>
    {
        /// <summary>Tracked lookup by the stored SHA-256 hash (the only way tokens are addressed).</summary>
        Task<RefreshTokenEntity?> GetByHash(string tokenHash, CancellationToken cancellationToken = default);

        /// <summary>Revokes every still-active token of a family in one set-based statement.</summary>
        Task RevokeFamily(string familyId, DateTime revokedAt, CancellationToken cancellationToken = default);
    }
}
