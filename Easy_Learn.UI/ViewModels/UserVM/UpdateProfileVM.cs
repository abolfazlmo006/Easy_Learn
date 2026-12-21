using Microsoft.AspNetCore.Http;

namespace Easy_Learn.UI.ViewModels.UserVM
{
    public class UpdateProfileVM
    {
        [Required(ErrorMessage = "لطفاً نام و نام خانوادگی را وارد کنید")]
        [MaxLength(100, ErrorMessage = "نام و نام خانوادگی نمی‌تواند بیشتر از ۱۰۰ کاراکتر باشد")]
        [Display(Name = "نام و نام خانوادگی")]
        public string Full_Name { get; set; } = string.Empty;

        [Range(5, 120, ErrorMessage = "سن باید بین ۵ تا ۱۲۰ سال باشد")]
        [Display(Name = "سن")]
        public int Age { get; set; }

        public string? Avatar { get; set; }

        public string? Email { get; set; }

        [Display(Name = "تصویر پروفایل")]
        public IFormFile? AvatarFile { get; set; }
    }
}
