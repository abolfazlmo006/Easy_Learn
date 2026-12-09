using Easy_Learn.Domain.Enums;

namespace Easy_Learn.Domain.Entities
{
    public class RequestForTeacherEntity
    {
        public int Id { get; set; }
        public string Descrption { get; set; }
        public string Address_Resumes { get; set; }
        public string Mobile { get; set; }
        public string Email { get; set; }
        public string UserId { get; set; }
        public UserEntity User { get; set; }
        public DateTime CreatedTime { get; set; }

        /// <summary>Pending | Approved | Rejected</summary>
        public RequestStatus Status { get; set; } = RequestStatus.Pending;
        public string RejectReason { get; set; }
        public DateTime? VerifiedTime { get; set; }
    }
}
