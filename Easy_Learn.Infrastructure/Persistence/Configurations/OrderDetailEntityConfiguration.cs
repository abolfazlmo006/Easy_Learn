using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class OrderDetailEntityConfiguration : IEntityTypeConfiguration<OrderDetailEntity>
    {
        public void Configure(EntityTypeBuilder<OrderDetailEntity> builder)
        {
            // Financial line item: the course it points at must not be hard-deleted
            // (courses are soft-deleted anyway) so the purchase history stays intact.
            builder.HasOne(d => d.Course)
                .WithMany(c => c.OrderDetails)
                .HasForeignKey(d => d.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
