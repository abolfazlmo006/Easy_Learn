using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class CommentReplyEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!; // required column
        public DateTime CreateTime { get; set; }
        public DateTime? ModifilyTime { get; set; }
        public int CommentId { get; set; }
        public CommentEntity Comment { get; set; } = null!; // required relationship
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
    }
}