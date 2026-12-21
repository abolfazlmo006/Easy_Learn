namespace Easy_Learn.UI.ViewModels.UserVM
{
    public class GetNotificationVM
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public string Message { get; set; }

        public DateTimeOffset DateTime { get; set; }

        public bool IsRead { get; set; }
    }
}
