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
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Main role for the badge - priority Admin > Teacher > User.
        /// (Previously FirstOrDefault, which had random role order and showed the admin as "User")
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

        /// <summary>All roles for the tooltip</summary>
        public string AllRoles => Roles != null && Roles.Any() ? string.Join("، ", Roles) : "User";
    }
}
