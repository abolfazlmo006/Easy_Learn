namespace Easy_Learn.Application.DTOs.AdminDto
{
    public class AdminQuestionListDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string FullName { get; set; }
        public string UserName { get; set; }
        public DateTime CreatedTime { get; set; }
        public int AnswerCount { get; set; }
    }
}
