using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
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

            // Enrollment is an owned join row: it follows the course and the user.
            builder.HasOne(c => c.Course)
                .WithMany(s => s.Students)
                .HasForeignKey(c => c.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(c => c.User)
                .WithMany(u => u.Courses)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
