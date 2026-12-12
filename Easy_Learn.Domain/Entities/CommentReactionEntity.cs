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
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
        public int CommentId { get; set; }
        public CommentEntity Comment { get; set; } = null!; // required relationship
        public bool IsLike { get; set; } // true = like, false = dislike
        public DateTime CreateTime { get; set; }
    }
}
