using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class CategoryEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!; // required column
        public List<CourseEntity>? Courses { get; set; }
        public string Description { get; set; } = null!; // required column
    }
}
