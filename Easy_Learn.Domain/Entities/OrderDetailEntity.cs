using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class OrderDetailEntity
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public OrderEntity Order { get; set; } = null!; // required relationship
        public int CourseId { get; set; }
        public CourseEntity Course { get; set; } = null!; // required relationship
    }
}
