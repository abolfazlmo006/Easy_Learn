using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class CourseEntityUserEntity
    {
        public int CourseId { get; set; }
        public string UserId { get; set; } = null!; // required column
        public CourseEntity Course { get; set; } = null!; // required relationship
        public UserEntity User { get; set; } = null!; // required relationship
    }
}
