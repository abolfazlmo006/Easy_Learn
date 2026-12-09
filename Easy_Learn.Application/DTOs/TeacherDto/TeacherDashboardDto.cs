namespace Easy_Learn.Application.DTOs.TeacherDto
{
    public class TeacherDashboardDto
    {
        public int CourseCount { get; set; }
        public int ApprovedCourseCount { get; set; }
        public int PendingCourseCount { get; set; }
        public int StudentCount { get; set; }
        public int VideoCount { get; set; }
        public int QuestionCount { get; set; }
        public int UnansweredQuestionCount { get; set; }
        public int CommentCount { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<TeacherCourseCardDto> RecentCourses { get; set; } = new();
    }

    public class TeacherCourseCardDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Image { get; set; }
        public bool IsSuccess { get; set; }
        public bool IsFree { get; set; }
        public decimal Price { get; set; }
        public int StudentCount { get; set; }
        public int VideoCount { get; set; }
    }

    public class TeacherCourseDetailDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Short_Description { get; set; }
        public string Image { get; set; }
        public bool IsSuccess { get; set; }
        public bool IsFree { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; }
        public string Level_Course { get; set; }
        public DateTime CreateTime { get; set; }
        public decimal Revenue { get; set; }
        public int StudentCount { get; set; }
        public List<TeacherStudentDto> Students { get; set; } = new();
        public List<TeacherVideoDto> Videos { get; set; } = new();
    }

    public class TeacherStudentDto
    {
        public string FullName { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
    }

    public class TeacherVideoDto
    {
        public int Id { get; set; }
        public string Title_Video { get; set; }
        public string Address_Video { get; set; }
        public bool IsSuccess { get; set; }
    }
}
