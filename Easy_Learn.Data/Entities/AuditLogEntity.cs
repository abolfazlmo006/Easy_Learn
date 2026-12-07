using System;

namespace Easy_Learn.Data.Entities
{
    /// <summary>
    /// لاگ کاربری (Audit) — ثبت عملیات مهم کاربران برای گزارش ادمین.
    /// UserName به صورت رشته ذخیره می‌شود (بدون FK) تا لاگ‌ها
    /// حتی بعد از حذف کاربر باقی بمانند.
    /// </summary>
    public class AuditLogEntity
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
        public string IpAddress { get; set; }
        public DateTime DateTime { get; set; }
        /// <summary>
        /// جزییات فنی خطا — stack trace یا درخواست HTTP کامل (فقط برای Action های خطا)
        /// </summary>
        public string Details { get; set; }
    }
}
