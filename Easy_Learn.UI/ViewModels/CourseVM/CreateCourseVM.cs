using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.UI.ViewModels.CourseVM
{
    public class CreateCourseVM
    {
        [Display(Name = "نام دوره")]
        [Required(ErrorMessage = "فیلد نام دوره الزامی است")]
        public string Name { get; set; }

        [Display(Name = "توضیحات کوتاه")]
        [Required(ErrorMessage = "فیلد توضیحات کوتاه دوره الزامی است")]
        public string ShortDescription { get; set; }

        [Display(Name = "توضیحات کامل")]
        [Required(ErrorMessage = "فیلد توضیحات دوره الزامی است")]
        public string Description { get; set; }

        public ICollection<string>? Prerequisite { get; set; }

        [Display(Name = "قیمت (تومان)")]
        public decimal? Price { get; set; }

        // Server-controlled moderation state; kept for DTO compatibility only.
        [Display(Name = "وضعیت")]
        public string? Status { get; set; }

        [Display(Name = "سطح دوره")]
        [Required(ErrorMessage = "فیلد سطح دوره الزامی است")]
        public string CourseLevel { get; set; }

        [Display(Name = "دوره رایگان است")]
        public bool IsFree { get; set; }

        [Display(Name = "تصویر دوره")]
        [Required(ErrorMessage = "فیلد تصویر دوره الزامی است")]
        public IFormFile Image { get; set; }

        [Display(Name = "دسته‌بندی")]
        [Required(ErrorMessage = "فیلد دسته‌بندی الزامی است")]
        public int CategoryId { get; set; }
        public List<string>? TodoItems { get; set; }

    }
}
