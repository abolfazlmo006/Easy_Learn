using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using Easy_Learn.Domain.Enums;

namespace Easy_Learn.Domain.Entities
{
    public class OrderEntity : IVersionedEntity
    {
        public int Id { get; set; }
        public int Version { get; set; }
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
        public bool IsPaid { get; set; }
        /// <summary>
        /// Read-only view over <see cref="IsPaid"/>. The bit column stays the source of
        /// truth; replacing it with a persisted status is a follow-up task.
        /// </summary>
        [NotMapped]
        public OrderStatus Status => IsPaid ? OrderStatus.Paid : OrderStatus.Pending;
        public List<OrderDetailEntity>? OrderDetails { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
    }
}
