using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Easy_Learn.Domain.Entities
{
    public class AnswerQuestionEntity
    {
        public int Id { get; set; }
        public string Description { get; set; } = null!; // required column
        public DateTime CreatedTime { get; set; }
        public int QuestionCourseId { get; set; }
        public QuestionCourseEntity QuestionCourse { get; set; } = null!; // required relationship
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
    }
}
