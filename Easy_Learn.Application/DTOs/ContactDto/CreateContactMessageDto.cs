namespace Easy_Learn.Application.DTOs.ContactDto
{
    public class CreateContactMessageDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;

        /// <summary>Hidden honeypot field; human users leave this blank.</summary>
        public string? Website { get; set; }
    }
}
