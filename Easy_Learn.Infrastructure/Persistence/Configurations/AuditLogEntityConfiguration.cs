using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class AuditLogEntityConfiguration : IEntityTypeConfiguration<AuditLogEntity>
    {
        public void Configure(EntityTypeBuilder<AuditLogEntity> builder)
        {
            builder.Property(a => a.UserName).HasMaxLength(256);
            builder.Property(a => a.Action).HasMaxLength(100);
            builder.Property(a => a.Description).HasMaxLength(4000);
            builder.Property(a => a.IpAddress).HasMaxLength(100);
            builder.Property(a => a.Details).HasMaxLength(4000);

            // Admin log pages filter by date range and sort by DateTime descending.
            builder.HasIndex(a => a.DateTime);
        }
    }
}
