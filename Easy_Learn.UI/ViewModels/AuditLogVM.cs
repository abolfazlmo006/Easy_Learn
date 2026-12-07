namespace Easy_Learn.UI.ViewModels
{
    /// <summary>
    /// ViewModel نمایش لاگ کاربری در پنل ادمین.
    /// DateTime از API به صورت UTC می‌آید و هنگام نمایش به وقت ایران تبدیل می‌شود.
    /// </summary>
    public class AuditLogVM
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
        public string IpAddress { get; set; }
        public DateTime DateTime { get; set; }

        /// <summary>جزییات فنی خطا — stack trace یا curl درخواست (فقط برای خطاها)</summary>
        public string Details { get; set; }

        /// <summary>UTC → وقت ایران (UTC+3:30)</summary>
        public DateTime IranTime => DateTime.AddHours(3.5);

        /// <summary>آیا این رکورد یک خطای گزارش‌شده است؟</summary>
        public bool IsError => !string.IsNullOrEmpty(Action) && Action.StartsWith("Error[");
    }
}
