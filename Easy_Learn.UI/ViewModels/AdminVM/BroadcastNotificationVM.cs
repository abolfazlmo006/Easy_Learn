using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.UI.ViewModels.AdminVM
{
    public class BroadcastNotificationVM
    {
        [Required(ErrorMessage = "عنوان اعلان الزامی است")]
        [MaxLength(120, ErrorMessage = "عنوان نباید بیشتر از ۱۲۰ نویسه باشد")]
        public string Title { get; set; }

        [Required(ErrorMessage = "متن اعلان الزامی است")]
        [MaxLength(1000, ErrorMessage = "متن نباید بیشتر از ۱۰۰۰ نویسه باشد")]
        public string Message { get; set; }

        public string Audience { get; set; } = "all";
    }
}
