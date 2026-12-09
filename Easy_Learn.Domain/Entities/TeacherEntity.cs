using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class TeacherEntity
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
        public List<CourseEntity>? Courses { get; set; }

    }
}
