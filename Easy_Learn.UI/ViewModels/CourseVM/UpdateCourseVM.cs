using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.UI.ViewModels.CourseVM
{
    public class UpdateCourseVM
    {
        [Display(Name = "نام دوره")]
        [Required(ErrorMessage = "این فیلد الزامی است")]
        public string Name { get; set; }

        [Display(Name = "توضیحات کوتاه")]
        [Required(ErrorMessage = "این فیلد الزامی است")]
        public string ShortDescription { get; set; }

        [Display(Name = "توضیحات کامل")]
        [Required(ErrorMessage = "این فیلد الزامی است")]
        public string Description { get; set; }

        public ICollection<string>? Prerequisite { get; set; }

        [Display(Name = "قیمت (تومان)")]
        public decimal? Price { get; set; }

        // Server-controlled moderation state; only admins may change it.
        [Display(Name = "وضعیت")]
        public string? Status { get; set; }

        [Display(Name = "سطح دوره")]
        [Required(ErrorMessage = "این فیلد الزامی است")]
        public string CourseLevel { get; set; }

        [Display(Name = "دوره رایگان است")]
        public bool IsFree { get; set; }

        [Display(Name = "تصویر دوره")]
        public IFormFile? Image { get; set; }

        [Display(Name = "دسته‌بندی")]
        [Required(ErrorMessage = "این فیلد الزامی است")]
        public int CategoryId { get; set; }

        public string? OldImage { get; set; }
        public List<string>? TodoItems { get; set; }

    }
}
