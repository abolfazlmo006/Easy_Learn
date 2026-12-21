using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class NotificationEntityConfiguration : IEntityTypeConfiguration<NotificationEntity>
    {
        public void Configure(EntityTypeBuilder<NotificationEntity> builder)
        {
            builder.Property(n => n.Title).HasMaxLength(200);
            builder.Property(n => n.Message).HasMaxLength(4000);
            builder.Property(n => n.IsRead).HasDefaultValue(false);

            // Notifications are always read or deleted per user, newest first.
            builder.HasIndex(n => new { n.UserId, n.DateTime });

            // User-owned, transient rows: removed with the user.
            builder.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
