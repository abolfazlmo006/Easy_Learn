using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class ContactMessageEntityConfiguration : IEntityTypeConfiguration<ContactMessageEntity>
    {
        public void Configure(EntityTypeBuilder<ContactMessageEntity> builder)
        {
            builder.Property(c => c.FullName).IsRequired().HasMaxLength(120);
            builder.Property(c => c.Email).IsRequired().HasMaxLength(256);
            builder.Property(c => c.Phone).HasMaxLength(32);
            builder.Property(c => c.Subject).IsRequired().HasMaxLength(200);
            builder.Property(c => c.Message).IsRequired().HasMaxLength(4000);
            builder.Property(c => c.AdminReply).HasMaxLength(4000);
            builder.Property(c => c.RepliedBy).HasMaxLength(120);

            builder.Property(c => c.Status)
                .HasConversion(
                    v => v.ToString(),
                    v => ContactMessageStatusExtensions.FromString(v))
                .HasMaxLength(20);

            // Preserve contact submissions if a user account is ever hard-deleted.
            builder.HasOne<UserEntity>()
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasQueryFilter(c => !c.IsDeleted);

            builder.HasIndex(c => new { c.Status, c.CreatedAt });
            builder.HasIndex(c => c.CreatedAt);
        }
    }
}
