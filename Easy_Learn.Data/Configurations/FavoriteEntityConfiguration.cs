using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class FavoriteEntityConfiguration : IEntityTypeConfiguration<FavoriteEntity>
    {
        public void Configure(EntityTypeBuilder<FavoriteEntity> builder)
        {
            builder.HasKey(f => new
            {
                f.UserId,
                f.CourseId
            });
        }
    }
}
