using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class UserEntityConfiguration : IEntityTypeConfiguration<UserEntity>
    {
        public void Configure(EntityTypeBuilder<UserEntity> builder)
        {
            builder.Property(u => u.Full_Name).HasMaxLength(200);
            builder.Property(u => u.Avatar).HasMaxLength(260);

            // Optimistic concurrency: a user edits the profile while an admin changes
            // roles or activation. An int token is provider-agnostic (SQLite tests).
            builder.Property(u => u.Version).IsConcurrencyToken();

            // Soft delete: a deleted user disappears from every UserManager/DbSet query,
            // so FindByNameAsync/FindByEmailAsync (and therefore login) cannot see it.
            // Admin/audit screens that need deleted rows call IgnoreQueryFilters().
            builder.HasQueryFilter(u => !u.IsDeleted);

            // The teacher profile is owned by the user: a hard user delete removes it.
            // Course -> Teacher is Restrict, so a teacher that still owns courses blocks
            // the hard delete instead of silently deleting content.
            builder.HasOne(u => u.Teacher)
                .WithOne(t => t.User)
                .HasForeignKey<TeacherEntity>(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
