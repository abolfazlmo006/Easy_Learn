namespace Easy_Learn.UI.ViewModels.TeacherVM
{
    public class TeacherQuestionVM
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string StudentName { get; set; }
        public DateTime CreatedTime { get; set; }
        public int AnswerCount { get; set; }
    }

    public class TeacherCommentVM
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string StudentName { get; set; }
        public DateTime CreateTime { get; set; }
        public bool IsSuccess { get; set; }
        public int LikeCount { get; set; }
    }

    public class TeacherSalesVM
    {
        public long TotalRevenue { get; set; }
        public int SaleCount { get; set; }
        public List<TeacherSaleVM> Items { get; set; } = new();
    }

    public class TeacherSaleVM
    {
        public int OrderId { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string StudentName { get; set; }
        public int Price { get; set; }
        public DateTime? BuyTime { get; set; }
    }
}
