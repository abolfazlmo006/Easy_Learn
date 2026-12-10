using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class RequestForTeacherEntityConfiguration : IEntityTypeConfiguration<RequestForTeacherEntity>
    {
        public void Configure(EntityTypeBuilder<RequestForTeacherEntity> builder)
        {
            builder.Property(r => r.Description).HasMaxLength(4000);
            builder.Property(r => r.Address_Resumes).HasMaxLength(1000);
            builder.Property(r => r.Mobile).HasMaxLength(32);
            builder.Property(r => r.Email).HasMaxLength(256);
            builder.Property(r => r.RejectReason).HasMaxLength(1000);

            builder.Property(r => r.Status)
                .HasConversion(
                    v => v.ToString(),
                    v => RequestStatusExtensions.FromString(v))
                .HasMaxLength(20);

            // User-owned request: removed with the user on a hard delete.
            builder.HasOne(r => r.User)
                .WithOne(u => u.RequestForTeacher)
                .HasForeignKey<RequestForTeacherEntity>(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
