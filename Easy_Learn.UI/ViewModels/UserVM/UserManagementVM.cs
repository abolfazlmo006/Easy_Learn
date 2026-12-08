namespace Easy_Learn.UI.ViewModels.UserVM
{
    public class GetUserDetailVM
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Full_Name { get; set; }
        public string Email { get; set; }
        public int Age { get; set; }
        public bool EmailConfirmed { get; set; }
        public bool IsLocked { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public List<string> Roles { get; set; } = new();

        public string Initial => string.IsNullOrWhiteSpace(Full_Name) ? "؟" : Full_Name.Trim().Substring(0, 1);
    }

    public class UpdateUserRolesVM
    {
        public string UserId { get; set; }
        public List<string> Roles { get; set; } = new();
    }
}
