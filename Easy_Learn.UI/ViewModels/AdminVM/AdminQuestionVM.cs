namespace Easy_Learn.UI.ViewModels.AdminVM
{
    public class AdminQuestionListVM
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

    public class AdminQuestionDetailVM
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Full_Name { get; set; }
        public DateTime CreatedTime { get; set; }
        public string UserName { get; set; }
        public List<AdminAnswerVM> AnswerQuestions { get; set; } = new();
    }

    public class AdminAnswerVM
    {
        public int Id { get; set; }
        public string Full_Name { get; set; }
        public string Description { get; set; }
        public DateTime CreatedTime { get; set; }
        public string UserName { get; set; }
    }
}
