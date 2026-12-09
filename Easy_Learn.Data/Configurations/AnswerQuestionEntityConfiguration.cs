using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class AnswerQuestionEntityConfiguration : IEntityTypeConfiguration<AnswerQuestionEntity>
    {
        public void Configure(EntityTypeBuilder<AnswerQuestionEntity> builder)
        {
            builder.Property(a => a.Description).HasMaxLength(4000);
        }
    }
}
