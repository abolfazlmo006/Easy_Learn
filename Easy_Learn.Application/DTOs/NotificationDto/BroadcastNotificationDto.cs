namespace Easy_Learn.Application.DTOs.NotificationDto
{
    public class BroadcastNotificationDto
    {
        public string Title { get; set; }
        public string Message { get; set; }

        /// <summary>all | User | Teacher | Admin</summary>
        public string Audience { get; set; } = "all";
    }
}
