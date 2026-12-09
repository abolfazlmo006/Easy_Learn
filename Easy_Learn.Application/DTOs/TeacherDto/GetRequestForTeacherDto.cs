using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.Application.DTOs.TeacherDto
{
    public class GetRequestForTeacherDto
    {
        public int Id { get; set; }
        public string Description { get; set; }
        [Url]
        public string Address_Resumes { get; set; }
        public string Mobile { get; set; }
        [EmailAddress]
        public string Email { get; set; }
        public string Status { get; set; }
        public string RejectReason { get; set; }
        public DateTime CreatedTime { get; set; }
        public string FullName { get; set; }
        public string UserName { get; set; }
    }
}
