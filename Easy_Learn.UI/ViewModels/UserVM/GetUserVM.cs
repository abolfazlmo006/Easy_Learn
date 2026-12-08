namespace Easy_Learn.UI.ViewModels.UserVM
{
    public class GetUserVM
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Full_Name { get; set; }
        public string Email { get; set; }
        public int Age { get; set; }
        public bool EmailConfirmed { get; set; }
        public bool IsLocked { get; set; }
        public List<string> Roles { get; set; }

        /// <summary>
        /// نقش اصلی برای badge — با اولویت Admin > Teacher > User.
        /// (قبلاً FirstOrDefault بود که ترتیب roles تصادفی بود و ادمین «کاربر» نمایش داده می‌شد)
        /// </summary>
        public string MainRole
        {
            get
            {
                if (Roles == null || !Roles.Any()) return "User";
                if (Roles.Contains("Admin")) return "Admin";
                if (Roles.Contains("Teacher")) return "Teacher";
                return "User";
            }
        }

        /// <summary>همه‌ی نقش‌ها برای tooltip</summary>
        public string AllRoles => Roles != null && Roles.Any() ? string.Join("، ", Roles) : "User";
    }
}
