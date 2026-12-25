using Easy_Learn.Domain.Enums;

namespace Easy_Learn.Domain.Entities
{
    public class ContactMessageEntity : ISoftDeletable
    {
        public int Id { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string Subject { get; set; } = null!;
        public string Message { get; set; } = null!;
        public string? UserId { get; set; }
        public ContactMessageStatus Status { get; set; } = ContactMessageStatus.New;
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
        public string? AdminReply { get; set; }
        public DateTime? RepliedAt { get; set; }
        public string? RepliedBy { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
    }
}
