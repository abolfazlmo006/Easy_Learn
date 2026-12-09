using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class QuestionCourseEntityConfiguration : IEntityTypeConfiguration<QuestionCourseEntity>
    {
        public void Configure(EntityTypeBuilder<QuestionCourseEntity> builder)
        {
            builder.Property(q => q.Title).HasMaxLength(200);
            builder.Property(q => q.Description).HasMaxLength(4000);
        }
    }
}
