using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class CommentReactionEntity
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public UserEntity User { get; set; }
        public int CommentId { get; set; }
        public CommentEntity Comment { get; set; }
        public bool IsLike { get; set; } // true = like, false = dislike
        public DateTime CreateTime { get; set; }
    }
}