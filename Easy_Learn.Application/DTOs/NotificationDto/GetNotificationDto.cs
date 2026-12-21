namespace Easy_Learn.Application.DTOs.NotificationDto
{
    public class GetNotificationDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public DateTime DateTime { get; set; }
        public bool IsRead { get; set; }
    }
}
