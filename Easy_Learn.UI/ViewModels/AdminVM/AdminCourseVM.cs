namespace Easy_Learn.UI.ViewModels.AdminVM
{
    public class AdminCourseListVM
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Image { get; set; }
        public decimal Price { get; set; }
        public bool IsFree { get; set; }
        public bool IsSuccess { get; set; }
        public string RejectReason { get; set; }
        public DateTime CreateTime { get; set; }
        public string TeacherName { get; set; }
        public string CategoryName { get; set; }
        public int StudentCount { get; set; }
        public int VideoCount { get; set; }
        public bool IsDeleted { get; set; }

        public bool IsPending => !IsSuccess && string.IsNullOrEmpty(RejectReason);
        public bool IsRejected => !IsSuccess && !string.IsNullOrEmpty(RejectReason);
        public string StatusLabel => IsSuccess ? "تاییدشده" : IsRejected ? "ردشده" : "در انتظار";
    }
}
