using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class RefreshTokenEntityConfiguration : IEntityTypeConfiguration<RefreshTokenEntity>
    {
        public void Configure(EntityTypeBuilder<RefreshTokenEntity> builder)
        {
            // Hashes are fixed-size hex strings (SHA-256 = 32 bytes = 64 chars).
            builder.Property(t => t.TokenHash).HasMaxLength(64);
            builder.Property(t => t.FamilyId).HasMaxLength(32);
            builder.Property(t => t.ReplacedByTokenHash).HasMaxLength(64);

            // Every lookup is by hash (refresh/revoke), and a hash is unique per token.
            builder.HasIndex(t => t.TokenHash).IsUnique();
            // Family-wide revocation on reuse detection.
            builder.HasIndex(t => t.FamilyId);

            // A rotation is a single-use claim: the second concurrent writer loses.
            builder.Property(t => t.Version).IsConcurrencyToken();

            // Tokens are user-owned transient rows: a hard user delete removes them.
            builder.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
