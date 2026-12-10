using Easy_Learn.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Easy_Learn.Infrastructure.Persistence.Configurations
{
    public class OrderEntityConfiguration : IEntityTypeConfiguration<OrderEntity>
    {
        public void Configure(EntityTypeBuilder<OrderEntity> builder)
        {
            builder.Property(o => o.TotalPrice).HasPrecision(18, 2);

            // Optimistic concurrency: checkout and order-line edits can run at the same
            // time. An int token works on SQLite as well as SQL Server.
            builder.Property(o => o.Version).IsConcurrencyToken();

            // Orders are listed per user and by purchase time.
            builder.HasIndex(o => new { o.UserId, o.BuyTime });

            // Financial record: a hard user delete must not erase order history.
            builder.HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Order lines are owned by the order: hard cascade.
            builder.HasMany(o => o.OrderDetails)
                .WithOne(d => d.Order)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
