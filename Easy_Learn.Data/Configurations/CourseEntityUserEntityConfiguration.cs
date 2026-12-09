using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class CourseEntityUserEntityConfiguration : IEntityTypeConfiguration<CourseEntityUserEntity>
    {
        public void Configure(EntityTypeBuilder<CourseEntityUserEntity> builder)
        {
            builder.HasKey(c => new
            {
                c.CourseId,
                c.UserId
            });
        }
    }
}
