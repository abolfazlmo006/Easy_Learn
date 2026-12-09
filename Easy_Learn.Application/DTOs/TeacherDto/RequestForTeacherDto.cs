using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.Application.DTOs.TeacherDto
{
    public class RequestForTeacherDto
    {
        public string Description { get; set; }
        [Url]
        public string Address_Resumes { get; set; }
        public string Mobile { get; set; }
        [EmailAddress]
        public string Email { get; set; }
    }
}
