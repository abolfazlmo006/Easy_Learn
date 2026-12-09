using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class VideoEntityConfiguration : IEntityTypeConfiguration<VideoEntity>
    {
        public void Configure(EntityTypeBuilder<VideoEntity> builder)
        {
            builder.Property(v => v.Address_Video).HasMaxLength(1000);
            builder.Property(v => v.Title_Video).HasMaxLength(200);
        }
    }
}
