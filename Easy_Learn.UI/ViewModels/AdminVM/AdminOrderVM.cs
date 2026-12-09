namespace Easy_Learn.UI.ViewModels.AdminVM
{
    public class AdminOrderListVM
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
        public bool FinalPrice { get; set; }
        public int ItemCount { get; set; }
    }

    public class AdminOrderDetailVM
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
        public bool FinalPrice { get; set; }
        public List<AdminOrderItemVM> Items { get; set; } = new();
    }

    public class AdminOrderItemVM
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string TeacherName { get; set; }
        public decimal Price { get; set; }
        public string Image { get; set; }
    }
}
