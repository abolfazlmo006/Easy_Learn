namespace Easy_Learn.Application.DTOs.UserDto
{
    public class UpdateProfileDto
    {
        public string Full_Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string? Avatar { get; set; }
    }
}
