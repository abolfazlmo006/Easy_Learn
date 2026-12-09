namespace Easy_Learn.Domain.Entities
{
    public class QuestionCourseEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!; // required column
        public string Description { get; set; } = null!; // required column
        public DateTime CreatedTime { get; set; }
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
        public int CourseId { get; set; }
        public CourseEntity Course { get; set; } = null!; // required relationship
        public List<AnswerQuestionEntity>? AnswersQuestion { get; set; }
    }
}
