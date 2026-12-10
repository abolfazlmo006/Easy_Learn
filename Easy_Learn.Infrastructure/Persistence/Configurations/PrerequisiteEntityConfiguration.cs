using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class PrerequisiteEntityConfiguration : IEntityTypeConfiguration<PrerequisiteEntity>
    {
        public void Configure(EntityTypeBuilder<PrerequisiteEntity> builder)
        {
            builder.Property(p => p.Name).HasMaxLength(200);
        }
    }
}
