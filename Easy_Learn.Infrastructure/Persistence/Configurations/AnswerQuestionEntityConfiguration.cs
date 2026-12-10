using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class AnswerQuestionEntityConfiguration : IEntityTypeConfiguration<AnswerQuestionEntity>
    {
        public void Configure(EntityTypeBuilder<AnswerQuestionEntity> builder)
        {
            builder.Property(a => a.Description).HasMaxLength(4000);

            // Owned child of the question: hard cascade.
            builder.HasOne(a => a.QuestionCourse)
                .WithMany(q => q.AnswersQuestion)
                .HasForeignKey(a => a.QuestionCourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // Authored content: a hard user delete must not erase answers silently.
            builder.HasOne(a => a.User)
                .WithMany(u => u.AnswersQuestion)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
