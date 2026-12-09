using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class RequestForTeacherEntityConfiguration : IEntityTypeConfiguration<RequestForTeacherEntity>
    {
        public void Configure(EntityTypeBuilder<RequestForTeacherEntity> builder)
        {
            builder.Property(r => r.Status)
                .HasConversion(
                    v => v.ToString(),
                    v => RequestStatusExtensions.FromString(v))
                .HasMaxLength(20)
                .HasColumnType("nvarchar(max)");
        }
    }
}
