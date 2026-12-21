using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.UI.ViewModels.UserVM
{
    public class ChangePasswordVM
    {
        [Required(ErrorMessage = "وارد کردن رمز عبور فعلی الزامی است.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور فعلی")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "وارد کردن رمز عبور جدید الزامی است.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور جدید")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "تکرار رمز عبور جدید الزامی است.")]
        [Compare(nameof(NewPassword), ErrorMessage = "تکرار رمز عبور جدید با رمز عبور جدید مطابقت ندارد.")]
        [DataType(DataType.Password)]
        [Display(Name = "تکرار رمز عبور جدید")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
