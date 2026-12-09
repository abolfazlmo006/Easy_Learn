namespace Easy_Learn.UI.ViewModels.AdminVM
{
    public class AdminDashboardVM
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

        public List<AdminSalesPointVM> SalesLast7Days { get; set; } = new();
        public List<AdminRecentOrderVM> RecentOrders { get; set; } = new();
        public List<AdminRecentUserVM> RecentUsers { get; set; } = new();
    }

    public class AdminSalesPointVM
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
    }

    public class AdminRecentOrderVM
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
        public bool FinalPrice { get; set; }
    }

    public class AdminRecentUserVM
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
    }

    public class AdminHomeVM
    {
        public AdminDashboardVM Dashboard { get; set; } = new();
        public List<CourseVM.CourseDetailVM> Courses { get; set; } = new();
    }
}
