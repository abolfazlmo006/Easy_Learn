namespace Easy_Learn.UI.ViewModels.TeacherVM
{
    public class GetRequestForTeacherVM
    {
        public int Id { get; set; } = default!;

        public string Description { get; set; }

        public Uri Address_Resumes { get; set; }

        public string Mobile { get; set; }

        public string Email { get; set; }

        public string Status { get; set; }

        public string RejectReason { get; set; }

        public DateTime CreatedTime { get; set; }

        public string FullName { get; set; }

        public string UserName { get; set; }

        public bool IsPending => string.IsNullOrEmpty(Status) || Status == "Pending";

        public bool IsApproved => Status == "Approved";

        public string StatusLabel => IsApproved ? "تایید شده" : Status == "Rejected" ? "رد شده" : "در انتظار";

        public string Initial => string.IsNullOrWhiteSpace(FullName) ? "؟" : FullName.Trim().Substring(0, 1);
    }
}
