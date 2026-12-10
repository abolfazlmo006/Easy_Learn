using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class CommentEntityConfiguration : IEntityTypeConfiguration<CommentEntity>
    {
        public void Configure(EntityTypeBuilder<CommentEntity> builder)
        {
            builder.Property(c => c.Title).HasMaxLength(4000);

            // Soft delete: hidden from normal queries, still reachable with IgnoreQueryFilters.
            builder.HasQueryFilter(c => !c.IsDeleted);

            // A hard delete of the author or the course must not erase comments silently.
            builder.HasOne(c => c.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Replies and reactions are owned children of the comment: their hard
            // cascade is declared on the dependent configuration files.
        }
    }
}
