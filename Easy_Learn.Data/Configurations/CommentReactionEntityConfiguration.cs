using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class CommentReactionEntityConfiguration : IEntityTypeConfiguration<CommentReactionEntity>
    {
        public void Configure(EntityTypeBuilder<CommentReactionEntity> builder)
        {
            // A user can react to a comment only once; also serves per-comment lookups.
            builder.HasIndex(r => new { r.CommentId, r.UserId }).IsUnique();
        }
    }
}
