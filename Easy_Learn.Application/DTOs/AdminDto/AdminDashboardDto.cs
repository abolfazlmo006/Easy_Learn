namespace Easy_Learn.Application.DTOs.AdminDto
{
    /// <summary>
    /// Aggregated admin dashboard statistics.
    /// </summary>
    public class AdminDashboardDto
    {
        public int UserCount { get; set; }
        public int TeacherCount { get; set; }
        public int AdminCount { get; set; }

        public int CourseCount { get; set; }
        public int PendingCourseCount { get; set; }

        public int VideoCount { get; set; }
        public int PendingVideoCount { get; set; }

        public int CommentCount { get; set; }
        public int PendingCommentCount { get; set; }

        public int OrderCount { get; set; }
        public int PaidOrderCount { get; set; }
        public decimal TotalRevenue { get; set; }

        public int TeacherRequestCount { get; set; }

        public List<AdminSalesPointDto> SalesLast7Days { get; set; } = new();
        public List<AdminRecentOrderDto> RecentOrders { get; set; } = new();
        public List<AdminRecentUserDto> RecentUsers { get; set; } = new();
    }

    public class AdminSalesPointDto
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
    }

    public class AdminRecentOrderDto
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
        public bool FinalPrice { get; set; }
    }

    public class AdminRecentUserDto
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
    }
}
