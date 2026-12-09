using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Data.Configurations
{
    public class OrderEntityConfiguration : IEntityTypeConfiguration<OrderEntity>
    {
        public void Configure(EntityTypeBuilder<OrderEntity> builder)
        {
            builder.Property(o => o.Total_Price).HasPrecision(18, 2);

            // Orders are listed per user and by purchase time.
            builder.HasIndex(o => new { o.UserId, o.BuyTime });
        }
    }
}
