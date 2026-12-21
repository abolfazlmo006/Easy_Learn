using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class NotificationEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!; // required column
        public string Message { get; set; } = null!; // required column
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
        public DateTime DateTime { get; set; }
        public bool IsRead { get; set; }
    }
}
