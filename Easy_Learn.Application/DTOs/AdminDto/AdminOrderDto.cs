namespace Easy_Learn.Application.DTOs.AdminDto
{
    public class AdminOrderListDto
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
        public bool FinalPrice { get; set; }
        public int ItemCount { get; set; }
    }

    public class AdminOrderDetailDto
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
        public bool FinalPrice { get; set; }
        public List<AdminOrderItemDto> Items { get; set; } = new();
    }

    public class AdminOrderItemDto
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string TeacherName { get; set; }
        public decimal Price { get; set; }
        public string Image { get; set; }
    }
}
