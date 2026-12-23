using System.ComponentModel.DataAnnotations;

namespace Easy_Learn.UI.ViewModels.CategoryVM
{
    public class UpdateCategoryVM
    {
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "فیلد عنوان دسته‌بندی الزامی است")]
        public string Title { get; set; }

        [Display(Name = "توضیحات")]
        [Required(ErrorMessage = "فیلد توضیحات دسته‌بندی الزامی است")]
        public string Description { get; set; }
    }
}
