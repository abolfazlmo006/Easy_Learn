using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class CommentReactionEntityConfiguration : IEntityTypeConfiguration<CommentReactionEntity>
    {
        public void Configure(EntityTypeBuilder<CommentReactionEntity> builder)
        {
            // A user can react to a comment only once; also serves per-comment lookups.
            builder.HasIndex(r => new { r.CommentId, r.UserId }).IsUnique();

            // Owned child of a comment: removed with it on a true hard delete.
            builder.HasOne(r => r.Comment)
                .WithMany()
                .HasForeignKey(r => r.CommentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Authored content: a hard user delete must not erase reactions silently.
            builder.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
