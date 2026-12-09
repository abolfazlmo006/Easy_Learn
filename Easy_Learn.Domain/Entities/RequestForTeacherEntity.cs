using Easy_Learn.Domain.Enums;

namespace Easy_Learn.Domain.Entities
{
    public class RequestForTeacherEntity
    {
        public int Id { get; set; }
        public string Description { get; set; } = null!; // required column
        public string Address_Resumes { get; set; } = null!; // required column
        public string Mobile { get; set; } = null!; // required column
        public string Email { get; set; } = null!; // required column
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship
        public DateTime CreatedTime { get; set; }

        /// <summary>Pending | Approved | Rejected</summary>
        public RequestStatus Status { get; set; } = RequestStatus.Pending;
        public string RejectReason { get; set; } = null!; // required column
        public DateTime? VerifiedTime { get; set; }
    }
}
