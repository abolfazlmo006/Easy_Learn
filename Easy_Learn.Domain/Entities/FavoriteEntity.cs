using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class FavoriteEntity
    {
        public int CourseId { get; set; }
        public CourseEntity Course { get; set; } = null!; // required relationship
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
    }
}
