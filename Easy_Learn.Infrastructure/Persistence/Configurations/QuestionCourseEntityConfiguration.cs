using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class QuestionCourseEntityConfiguration : IEntityTypeConfiguration<QuestionCourseEntity>
    {
        public void Configure(EntityTypeBuilder<QuestionCourseEntity> builder)
        {
            builder.Property(q => q.Title).HasMaxLength(200);
            builder.Property(q => q.Description).HasMaxLength(4000);

            // Authored content: a hard user delete must not erase questions silently.
            builder.HasOne(q => q.User)
                .WithMany(u => u.QuestionsCourse)
                .HasForeignKey(q => q.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Owned by the course: hard cascade (also declared on CourseEntityConfiguration).
            builder.HasOne(q => q.Course)
                .WithMany(c => c.QuestionsCourse)
                .HasForeignKey(q => q.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
