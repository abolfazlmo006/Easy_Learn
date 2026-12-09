using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class CommentEntity : ISoftDeletable
    {
        public int Id { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string Title { get; set; } = null!; // required column
        public bool Private { get; set; }
        public bool IsSuccess { get; set; }
        public DateTime CreateTime { get; set; }
        public DateTime? ModifilyTime { get; set; }
        public int CourseId { get; set; }
        public CourseEntity Course { get; set; } = null!; // required relationship
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
    }
}
