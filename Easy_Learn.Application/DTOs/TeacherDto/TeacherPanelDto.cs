namespace Easy_Learn.Application.DTOs.TeacherDto
{
    public class TeacherQuestionDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string StudentName { get; set; }
        public DateTime CreatedTime { get; set; }
        public int AnswerCount { get; set; }
    }

    public class TeacherCommentDto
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

    public class TeacherSalesDto
    {
        public decimal TotalRevenue { get; set; }
        public int SaleCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public List<TeacherSaleDto> Items { get; set; } = new();
    }

    public class TeacherSaleDto
    {
        public int OrderId { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string StudentName { get; set; }
        public decimal Price { get; set; }
        public DateTime? BuyTime { get; set; }
    }
}
