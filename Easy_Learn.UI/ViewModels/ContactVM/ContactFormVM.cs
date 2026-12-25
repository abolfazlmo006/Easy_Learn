using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.UI.ViewModels.ContactVM
{
    public class ContactFormVM
    {
        [Display(Name = "نام و نام خانوادگی")]
        [Required(ErrorMessage = "لطفاً نام و نام خانوادگی خود را وارد کنید")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "نام و نام خانوادگی باید بین ۲ تا ۱۲۰ نویسه باشد")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "ایمیل")]
        [Required(ErrorMessage = "لطفاً ایمیل خود را وارد کنید")]
        [EmailAddress(ErrorMessage = "فرمت ایمیل معتبر نیست")]
        [StringLength(256, ErrorMessage = "ایمیل نباید بیشتر از ۲۵۶ نویسه باشد")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "شماره تماس (اختیاری)")]
        [RegularExpression(@"^[0-9+\-\s()]{7,20}$", ErrorMessage = "فرمت شماره تماس معتبر نیست")]
        [StringLength(32, ErrorMessage = "شماره تماس نباید بیشتر از ۳۲ نویسه باشد")]
        public string? Phone { get; set; }

        [Display(Name = "موضوع")]
        [Required(ErrorMessage = "لطفاً موضوع پیام را وارد کنید")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "موضوع باید بین ۳ تا ۲۰۰ نویسه باشد")]
        public string Subject { get; set; } = string.Empty;

        [Display(Name = "متن پیام")]
        [Required(ErrorMessage = "لطفاً متن پیام را وارد کنید")]
        [StringLength(4000, MinimumLength = 10, ErrorMessage = "متن پیام باید بین ۱۰ تا ۴۰۰۰ نویسه باشد")]
        public string Message { get; set; } = string.Empty;

        /// <summary>Hidden honeypot field to trap automated spam bots.</summary>
        public string? Website { get; set; }
    }
}
